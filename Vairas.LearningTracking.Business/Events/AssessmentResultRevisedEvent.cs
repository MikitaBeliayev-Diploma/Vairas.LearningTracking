namespace Vairas.LearningTracking.Business.Events;

public sealed record AssessmentResultRevisedEvent(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid AssessmentId,
    int Version,
    ResultStatus Status
);
