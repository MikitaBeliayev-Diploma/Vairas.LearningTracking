namespace Vairas.LearningTracking.Controllers.Training.Requests;

/// <summary>Evaluate prerequisites for one exact programme-owned assessment definition version.</summary>
public sealed record EvaluateReadinessRequest(Guid AssessmentDefinitionVersionId);
