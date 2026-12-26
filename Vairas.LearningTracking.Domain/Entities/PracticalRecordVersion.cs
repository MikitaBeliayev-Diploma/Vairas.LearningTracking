namespace Vairas.LearningTracking.Domain.Entities;

public sealed class PracticalRecordVersion : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid RecordId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid LessonId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public int Version { get; set; }
    public required Guid SourceSnapshotId { get; init; }
    public int? TrainingMinutes { get; set; }
    public string? DurationExplanation { get; set; }
    public decimal? DistanceKm { get; set; }
    public Validation Validation { get; set; }
    public string? ValidationReason { get; set; }
    public required Guid CreatedBy { get; init; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? CorrectionReason { get; set; }
}
