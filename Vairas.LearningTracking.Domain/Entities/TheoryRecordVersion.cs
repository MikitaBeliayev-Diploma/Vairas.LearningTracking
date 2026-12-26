namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TheoryRecordVersion : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid RecordId { get; init; }
    public required Guid LessonId { get; init; }
    public int Version { get; set; }
    public required Guid SourceSnapshotId { get; init; }
    public int TrainingMinutes { get; set; }
    public string? DurationExplanation { get; set; }
    public Validation Validation { get; set; }
    public required Guid CreatedBy { get; init; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? ConfirmedBy { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public string? CorrectionReason { get; set; }

    /// <summary>The teacher confirms the facts of this version.</summary>
    public void Confirm(Guid confirmedBy, DateTimeOffset confirmedAt)
    {
        ConfirmedBy = confirmedBy;
        ConfirmedAt = confirmedAt;
    }
}
