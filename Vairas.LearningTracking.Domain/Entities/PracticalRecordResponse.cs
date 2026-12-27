namespace Vairas.LearningTracking.Domain.Entities;

public sealed class PracticalRecordResponse : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid RecordId { get; init; }
    public required Guid RecordVersionId { get; init; }
    public long Sequence { get; set; }
    public required Guid ActorId { get; init; }
    public ResponseRole ActorRole { get; set; }
    public ResponseKind Response { get; set; }
    public DateTimeOffset RespondedAt { get; set; }
    public string? Reason { get; set; }
    public required Guid CommandId { get; init; }
}
