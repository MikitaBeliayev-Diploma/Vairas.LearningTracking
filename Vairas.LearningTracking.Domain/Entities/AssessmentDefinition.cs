namespace Vairas.LearningTracking.Domain.Entities;

public sealed class AssessmentDefinition : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ProgramId { get; init; }
    public string Code { get; set; } = "";
}
