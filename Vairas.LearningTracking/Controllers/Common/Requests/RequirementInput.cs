namespace Vairas.LearningTracking.Controllers.Common.Requests;

/// <summary>A directly owned prerequisite for exactly one assessment definition version.</summary>
public sealed record RequirementInput(
    Guid RequirementId,
    string Code,
    RequirementKind Kind,
    int? MinimumMinutes = null,
    Guid? PrerequisiteDefinitionVersionId = null,
    int? MinimumMark = null
);
