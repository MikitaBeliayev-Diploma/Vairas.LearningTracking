namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TrainingEvidenceSnapshot : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public EvidenceKind Kind { get; set; }
    public EvidenceStatus Status { get; set; }
    public Guid? ChecklistVersionId { get; set; }
    public long DependencyRevision { get; set; }
    public required Guid PreparedBy { get; init; }
    public DateTimeOffset PreparedAt { get; set; }
    public DateTimeOffset? SourceVerifiedAt { get; set; }
}
