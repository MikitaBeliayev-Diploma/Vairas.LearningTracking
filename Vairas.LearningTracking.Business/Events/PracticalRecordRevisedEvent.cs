namespace Vairas.LearningTracking.Business.Events;

public sealed record PracticalRecordRevisedEvent(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid LessonId,
    Guid RecordId,
    long PreviousRevision,
    long RecordRevision,
    DateTimeOffset RevisedAt
);
