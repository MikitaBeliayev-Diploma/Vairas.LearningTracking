namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TrainingEvidenceCheck : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid SnapshotId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public string CheckCode { get; set; } = "";
    public CheckScope CheckScope { get; set; }
    public Guid? EvidenceItemId { get; set; }
    public string FieldCode { get; set; } = "";
    public CheckOutcome Outcome { get; set; }
    public string Explanation { get; set; } = "";
}
