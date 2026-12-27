namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TrainingEvidenceItem : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid SnapshotId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public Guid? LessonId { get; set; }
    public Guid? PracticalRecordVersionId { get; set; }
    public Guid? TheoryAttendanceId { get; set; }
    public Guid? ResultVersionId { get; set; }
    public Guid? ReadinessDecisionId { get; set; }
    public long? RecordResponseSequence { get; set; }
    public int? CreditedMinutesAtSnapshot { get; set; }
    public string ObservedState { get; set; } = "";
    public string Explanation { get; set; } = "";
}
