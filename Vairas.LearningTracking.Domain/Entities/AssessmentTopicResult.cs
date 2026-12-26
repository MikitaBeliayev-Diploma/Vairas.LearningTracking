namespace Vairas.LearningTracking.Domain.Entities;

public sealed class AssessmentTopicResult : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ResultVersionId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public required Guid AssessmentTopicId { get; init; }
    public int Mark { get; set; }
    public string? Comment { get; set; }
}
