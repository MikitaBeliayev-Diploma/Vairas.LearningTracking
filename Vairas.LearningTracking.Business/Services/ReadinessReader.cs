namespace Vairas.LearningTracking.Business.Services;

public sealed class ReadinessReader(
    IStudentTrainingRepository trainingRepository,
    IReadinessRepository readinessRepository,
    ITrainingCreditCalculator creditCalculator
) : IReadinessReader
{
    public async Task<ReadinessDto> ReadAsync(AssessmentReadiness root, CancellationToken ct)
    {
        var evaluation = await readinessRepository
            .FindEvaluationAsync(root.CurrentEvaluationId!.Value, ct)
            .RequiredAsync();
        var requirements = await readinessRepository.ListRequirementResultsAsync(evaluation.Id, ct);
        var decision = root.CurrentDecisionId is Guid id
            ? await readinessRepository.FindDecisionAsync(id, ct).RequiredAsync()
            : null;
        var training = await trainingRepository.FindAsync(root.EnrollmentId, ct).RequiredAsync();
        var stale = training.DependencyRevision != evaluation.DependencyRevision || decision?.InvalidatedAt is not null;
        // AC-062: an approval cannot be used while the lessons behind it cannot be verified, so it is not shown as
        // one. Nothing is withdrawn: when the sources answer again, the same approval is shown as before.
        var unusable =
            decision?.Decision == Decision.Approved
            && !(await creditCalculator.CalculateAsync(root.EnrollmentId, ct)).SourcesVerified;
        var status =
            stale || unusable ? "ReevaluationRequired"
            : evaluation.FormalStatus != FormalStatus.Satisfied ? "RequirementsIncomplete"
            : decision is null ? "AwaitingAssessor"
            : decision.Decision.ToString();
        return new(
            evaluation.Id,
            root.Id,
            root.EnrollmentId,
            root.DefinitionVersionId,
            root.Revision,
            evaluation.FormalStatus,
            status,
            requirements
                .OrderBy(x => x.RequirementId)
                .Select(x => new RequirementCheckDto(
                    x.RequirementId,
                    x.Status,
                    x.ObservedMinutes,
                    x.ObservedMark,
                    x.Explanation
                ))
                .ToArray(),
            decision?.Id,
            decision?.Decision,
            stale,
            decision?.InvalidatedAt
        );
    }
}
