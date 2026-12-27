namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the scheduling service asks for before it plans a lesson or an assessment.</summary>
public interface IPlanningService
{
    Task<LearningPlanDto> PlanAsync(BuildLearningPlanCommand command, CancellationToken ct);
}
