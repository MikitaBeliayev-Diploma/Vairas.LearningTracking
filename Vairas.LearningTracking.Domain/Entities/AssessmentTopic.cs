namespace Vairas.LearningTracking.Domain.Entities;

public sealed class AssessmentTopic : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public required Guid TopicId { get; init; }
}
