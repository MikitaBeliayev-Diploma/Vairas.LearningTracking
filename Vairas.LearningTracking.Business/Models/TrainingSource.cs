namespace Vairas.LearningTracking.Business.Models;

/// <summary>Authoritative physical source. Actual times never represent credited teaching minutes.</summary>
public sealed record TrainingSource(
    Guid LessonId,
    Guid SchoolId,
    int LessonRevision,
    TrainingKind Kind,
    bool PhysicallyCompleted,
    bool SourceValid,
    DateTimeOffset? ActualStart,
    DateTimeOffset? ActualEnd,
    long? GroupMembershipRevision,
    Guid TeacherId,
    Guid? EnrollmentId,
    Guid? StudentId,
    Guid? VehicleId,
    Guid? GroupId
);
