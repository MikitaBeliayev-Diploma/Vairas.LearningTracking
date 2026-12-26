namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Versioned assessment content and independently versioned prerequisite list.</summary>
public sealed record AssessmentDefinitionDto(
    Guid DefinitionId,
    Guid DefinitionVersionId,
    string Code,
    string Name,
    TrainingKind TrainingKind,
    AssessmentStage Stage,
    int MinimumMark,
    int MaximumMark,
    int PassingMark,
    bool RequiredForCompletion,
    Guid[] TopicIds,
    AdmissionRequirementDto[] Requirements
);
