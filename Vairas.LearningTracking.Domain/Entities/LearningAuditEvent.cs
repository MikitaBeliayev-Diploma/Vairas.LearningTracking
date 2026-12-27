namespace Vairas.LearningTracking.Domain.Entities;

public sealed class LearningAuditEvent : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ActorId { get; init; }
    public DateTimeOffset OccurredAt { get; set; }
    public Channel Channel { get; set; }
    public string Action { get; set; } = "";
    public string TargetType { get; set; } = "";
    public required Guid TargetId { get; init; }
    public long? TargetVersion { get; set; }
    public string Outcome { get; set; } = "";
    public required Guid CorrelationId { get; init; }
    public Guid? CommandId { get; set; }
    public string? Reason { get; set; }
    public Guid? SourceSnapshotId { get; set; }
    public long? DependencyRevision { get; set; }
}
