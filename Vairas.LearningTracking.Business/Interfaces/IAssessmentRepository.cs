namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>An attempt at an assessment with the versions of its result and the marks by topic.</summary>
public interface IAssessmentRepository
{
    Task<Assessment?> FindAsync(Guid id, CancellationToken ct);
    Task<Assessment?> FindByAppointmentAsync(Guid appointmentId, CancellationToken ct);
    Task<IReadOnlyList<Assessment>> ListByEnrollmentAsync(Guid enrollmentId, CancellationToken ct);
    Task<IReadOnlyList<Assessment>> ListAttemptsAsync(
        Guid enrollmentId,
        Guid definitionVersionId,
        CancellationToken ct
    );
    Task<AssessmentResultVersion?> FindResultVersionAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AssessmentResultVersion>> ListResultVersionsAsync(Guid assessmentId, CancellationToken ct);
    Task<IReadOnlyList<AssessmentResultVersion>> ListResultVersionsOfEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    );
    Task<IReadOnlyList<AssessmentTopicResult>> ListTopicResultsAsync(
        IReadOnlyCollection<Guid> resultVersionIds,
        CancellationToken ct
    );
    void Add(Assessment assessment);
    void Add(AssessmentResultVersion version);
    void Add(AssessmentTopicResult topicResult);
}
