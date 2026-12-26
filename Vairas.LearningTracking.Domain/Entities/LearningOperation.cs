namespace Vairas.LearningTracking.Domain.Entities;

public sealed class LearningOperation : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ActorId { get; init; }
    public string Fingerprint { get; set; } = "";
    public string Command { get; set; } = "";
    public string ResultJson { get; set; } = "";
    public required Guid ResultId { get; init; }
    public DateTimeOffset AppliedAt { get; set; }
}
