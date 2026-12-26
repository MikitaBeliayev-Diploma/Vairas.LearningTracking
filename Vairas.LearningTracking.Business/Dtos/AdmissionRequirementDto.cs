namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>A directly owned prerequisite for exactly one assessment definition version.</summary>
public sealed record AdmissionRequirementDto(
    Guid RequirementId,
    string Code,
    RequirementKind Kind,
    int? MinimumMinutes = null,
    Guid? PrerequisiteDefinitionVersionId = null,
    int? MinimumMark = null
);
