namespace Vairas.LearningTracking.Domain.Entities;

public sealed class PracticalRecordTopic : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid RecordVersionId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public required Guid TopicId { get; init; }
}
