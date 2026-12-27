namespace Vairas.LearningTracking.Domain.Entities;

public sealed class ProgramRuleSource : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public string RuleCode { get; set; } = "";
    public string SourceUri { get; set; } = "";
    public string SourceEdition { get; set; } = "";
    public string Applicability { get; set; } = "";
    public Guid? VerifiedBy { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string UnitDescription { get; set; } = "";
}
