namespace Vairas.LearningTracking.Business.Services;

public sealed class ReadinessDecisionService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IReadinessRepository readinessRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    IReadinessReader readinessReader,
    TimeProvider clock
) : IReadinessDecisionService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandResult<ReadinessResponse>> DecideAsync(
        Guid school,
        Guid enrollment,
        ReadinessDecisionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(request.EvaluationId);
        InputRules.RequireText(request.Reason);
        if (!Enum.IsDefined(request.Decision))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireAssessor();
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "DecideReadiness",
            enrollment,
            request,
            actor,
            authority,
            async () =>
            {
                var evaluation = await readinessRepository
                    .FindEvaluationAsync(request.EvaluationId, ct)
                    .RequiredAsync();
                if (evaluation.EnrollmentId != enrollment)
                {
                    throw new NotFoundException(FailureReasons.NotFound);
                }

                var root = await readinessRepository.FindAsync(evaluation.ReadinessId, ct).RequiredAsync();
                if (
                    root.Revision != request.ExpectedRevision
                    || root.CurrentEvaluationId != evaluation.Id
                    || root.CurrentDecisionId is not null
                )
                {
                    throw new ConflictException(FailureReasons.ReadinessEvaluationStale);
                }

                var c = await creditCalculator.CalculateAsync(enrollment, ct);
                if (request.Decision == Decision.Approved)
                {
                    var current = ReadinessRules.Evaluate(
                        c,
                        await programRepository.ListRequirementsOfDefinitionAsync(evaluation.DefinitionVersionId, ct)
                    );
                    if (
                        evaluation.DependencyRevision != c.Training.DependencyRevision
                        || !c.SourcesVerified
                        || evaluation.FormalStatus != FormalStatus.Satisfied
                        || current.Any(x => x.Status != FormalStatus.Satisfied)
                    )
                    {
                        throw new UnprocessableEntityException(FailureReasons.ReadinessRequirementsNotSatisfied);
                    }
                }
                var decision = new ReadinessDecision
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    ReadinessId = root.Id,
                    EvaluationId = evaluation.Id,
                    EnrollmentId = enrollment,
                    ActorId = actor.UserId,
                    DecidedAt = Now,
                    Decision = request.Decision,
                    Reason = request.Reason,
                    AuthorityBasis = authority.AuthorityBasis,
                    CommandId = operation,
                };
                readinessRepository.Add(decision);
                root.CurrentDecisionId = decision.Id;
                root.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                return await readinessReader.ReadAsync(root, ct);
            },
            ct
        );
    }

    /// <summary>R.25 / AC-064: the whole decision history of the enrollment's readiness, newest first, for whoever may read
    /// its readiness.</summary>
    public async Task<ReadinessDecisionHistoryItem[]> ReadinessDecisionsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var roots = (await readinessRepository.ListByEnrollmentAsync(enrollment, ct)).ToDictionary(x => x.Id);
        var ids = roots.Keys.ToArray();
        return (await readinessRepository.ListDecisionsOfReadinessAsync(ids, ct))
            .OrderByDescending(x => x.DecidedAt)
            .ThenBy(x => x.Id)
            .Select(x => new ReadinessDecisionHistoryItem(
                x.Id,
                x.ReadinessId,
                roots[x.ReadinessId].DefinitionVersionId,
                roots[x.ReadinessId].ProgramVersionId,
                x.EvaluationId,
                x.Decision,
                x.Reason,
                x.ActorId,
                x.DecidedAt,
                x.AuthorityBasis,
                roots[x.ReadinessId].CurrentDecisionId == x.Id && x.InvalidatedAt is null,
                x.InvalidatedAt,
                x.InvalidationReason
            ))
            .ToArray();
    }
}
