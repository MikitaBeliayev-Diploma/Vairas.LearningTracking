namespace Vairas.LearningTracking.Domain.Entities;

public sealed class InboxMessage : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public string Producer { get; set; } = "";
    public string EventType { get; set; } = "";
    public required Guid AggregateId { get; init; }
    public long AggregateVersion { get; set; }
    public string Fingerprint { get; set; } = "";
    public DateTimeOffset ProcessedAt { get; set; }
}
