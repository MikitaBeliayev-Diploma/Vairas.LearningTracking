namespace Vairas.LearningTracking.Business.Services;

public sealed class NotificationSourceService(
    IUnitOfWork unitOfWork,
    IReadinessRepository readinessRepository,
    IAssessmentRepository assessmentRepository
) : INotificationSourceService
{
    public async Task<NotificationSourceResponse> ReadAsync(Guid school, Guid assessment, CancellationToken ct)
    {
        InputRules.RequireId(school);
        InputRules.RequireId(assessment);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var root = await assessmentRepository.FindAsync(assessment, ct).RequiredAsync();
        var latest = (await assessmentRepository.ListResultVersionsAsync(assessment, ct)).MaxBy(x => x.Version)
            ?? throw new ServiceUnavailableException(FailureReasons.AssessmentResultMissing);
        var decision = latest.ReadinessDecisionId is Guid id
            ? await readinessRepository.FindDecisionAsync(id, ct)
            : null;
        return new(
            school,
            assessment,
            root.Revision,
            "Assessment",
            LearningRules.HistoricalStatus(latest, decision).ToString(),
            null,
            null,
            [root.EnrollmentId],
            null,
            latest.AssessedAt,
            latest.Outcome.ToString()
        );
    }
}
