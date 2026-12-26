namespace Vairas.LearningTracking.Domain.Entities;

public sealed class ReportingDeclaration : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid SnapshotId { get; init; }
    public required Guid ActorId { get; init; }
    public DateTimeOffset DeclaredAt { get; set; }
    public string Statement { get; set; } = "";
    public required Guid CommandId { get; init; }
}
