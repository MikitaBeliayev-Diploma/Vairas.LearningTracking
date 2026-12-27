namespace Vairas.LearningTracking.Controllers.Training.Requests;

/// <summary>Explicit qualified assessor decision; it cannot bypass formal requirements.</summary>
public sealed record ReadinessDecisionRequest(
    Guid EvaluationId,
    Decision Decision,
    string Reason,
    long ExpectedRevision
);
