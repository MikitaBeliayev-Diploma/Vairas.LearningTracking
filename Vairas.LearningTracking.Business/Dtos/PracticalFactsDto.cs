namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Practical facts against an exact verified source snapshot.</summary>
public sealed record PracticalFactsDto(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid LessonId,
    Guid ProgramVersionId,
    Guid SourceSnapshotId,
    int TrainingMinutes,
    decimal DistanceKm,
    Guid[] TopicIds,
    string? DurationExplanation = null,
    long? ExpectedRevision = null,
    string? CorrectionReason = null
);
