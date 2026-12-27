namespace Vairas.LearningTracking.Domain.Entities;

public sealed class AdmissionRequirement : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public string Code { get; set; } = "";
    public RequirementKind Kind { get; set; }
    public int? MinimumMinutes { get; set; }
    public Guid? PrerequisiteDefinitionVersionId { get; set; }
    public int? MinimumMark { get; set; }
}
