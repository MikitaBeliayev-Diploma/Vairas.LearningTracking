namespace Vairas.LearningTracking.Domain.Entities;

public sealed class PolicyAttestation : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public string Checksum { get; set; } = "";
    public DateTimeOffset AttestedAt { get; set; }
}
