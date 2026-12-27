namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Whole-group theory facts, independent of practical dual confirmation.</summary>
public sealed record TheoryFactsDto(
    Guid SchoolId,
    Guid LessonId,
    Guid SourceSnapshotId,
    int TrainingMinutes,
    AttendanceDto[] AttendanceRows,
    string? DurationExplanation = null,
    long? ExpectedRevision = null,
    string? CorrectionReason = null
);
