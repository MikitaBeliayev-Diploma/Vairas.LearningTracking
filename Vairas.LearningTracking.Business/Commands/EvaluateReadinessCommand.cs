namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Evaluate prerequisites for one exact programme-owned assessment definition version.</summary>
public sealed record EvaluateReadinessCommand(Guid AssessmentDefinitionVersionId);
