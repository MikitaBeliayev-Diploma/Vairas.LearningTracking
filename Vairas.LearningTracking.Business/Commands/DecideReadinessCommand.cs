namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Explicit qualified assessor decision; it cannot bypass formal requirements.</summary>
public sealed record DecideReadinessCommand(Guid EvaluationId, Decision Decision, string Reason, long ExpectedRevision);
