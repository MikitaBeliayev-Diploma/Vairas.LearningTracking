namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TrainingTopic : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public string TopicKey { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}
