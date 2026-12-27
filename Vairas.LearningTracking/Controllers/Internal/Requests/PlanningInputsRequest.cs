namespace Vairas.LearningTracking.Controllers.Internal.Requests;

/// <summary>Scheduling supplies its authenticated resolved administrator identity.</summary>
public sealed record PlanningInputsRequest(DraftInputs Inputs, Guid ActorUserId);
