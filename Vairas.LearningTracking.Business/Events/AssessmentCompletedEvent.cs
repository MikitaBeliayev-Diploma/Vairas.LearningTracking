namespace Vairas.LearningTracking.Business.Events;

/// <summary>The payload of both AssessmentPassed and AssessmentFailed.</summary>
public sealed record AssessmentCompletedEvent(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid AssessmentId,
    DateTimeOffset AssessedAt
);
