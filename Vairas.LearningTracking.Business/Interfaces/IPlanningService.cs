namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the scheduling service asks for before it plans a lesson or an assessment.</summary>
public interface IPlanningService
{
    Task<LearningPlan> PlanAsync(PlanningInputsRequest request, CancellationToken ct);
}
