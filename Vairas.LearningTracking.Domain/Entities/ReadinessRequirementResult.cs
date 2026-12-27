namespace Vairas.LearningTracking.Domain.Entities;

public sealed class ReadinessRequirementResult : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid EvaluationId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public required Guid RequirementId { get; init; }
    public FormalStatus Status { get; set; }
    public int? ObservedMinutes { get; set; }
    public int? ObservedMark { get; set; }
    public string Explanation { get; set; } = "";
}
