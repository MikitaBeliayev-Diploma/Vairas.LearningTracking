namespace Vairas.LearningTracking.Domain.Entities;

public sealed class DocumentReleaseDecision : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid ActorId { get; init; }

    /// <summary>The evidence the document was rendered from; empty in decisions made before it was recorded.</summary>
    public Guid? SnapshotId { get; init; }

    /// <summary>What the decision was asked for; empty in decisions made before it was recorded.</summary>
    public string? Purpose { get; init; }
    public string Fingerprint { get; set; } = "";
    public string Status { get; set; } = "";
    public long EvaluatedRevision { get; set; }
    public DateTimeOffset DecidedAt { get; set; }
    public string Reason { get; set; } = "";
}
