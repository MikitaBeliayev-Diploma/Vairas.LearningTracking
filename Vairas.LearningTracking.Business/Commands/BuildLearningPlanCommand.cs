namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Scheduling supplies its authenticated resolved administrator identity.</summary>
public sealed record BuildLearningPlanCommand(DraftInputsDto Inputs, Guid ActorUserId);
