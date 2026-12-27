namespace Vairas.LearningTracking.Domain.Entities;

public sealed class AssessmentResultVersion : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid AssessmentId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public int Version { get; set; }
    public required Guid CommandId { get; init; }
    public ResultStatus Status { get; set; }
    public required Guid AssessorId { get; init; }
    public DateTimeOffset AssessedAt { get; set; }
    public required Guid RecordedBy { get; init; }
    public DateTimeOffset RecordedAt { get; set; }
    public int Mark { get; set; }
    public Outcome Outcome { get; set; }
    public Guid? ReadinessId { get; set; }
    public Guid? ReadinessDecisionId { get; set; }
    public string? Comment { get; set; }
    public string? CorrectionReason { get; set; }
    public DateTimeOffset? ReviewedInvalidationAt { get; set; }
}
