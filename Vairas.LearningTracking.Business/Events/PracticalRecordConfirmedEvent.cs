namespace Vairas.LearningTracking.Business.Events;

public sealed record PracticalRecordConfirmedEvent(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid LessonId,
    Guid RecordId,
    long RecordRevision,
    int CreditedDurationMinutes,
    DateTimeOffset ConfirmedAt
);
