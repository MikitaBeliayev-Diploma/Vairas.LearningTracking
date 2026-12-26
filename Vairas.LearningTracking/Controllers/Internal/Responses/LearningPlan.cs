namespace Vairas.LearningTracking.Controllers.Internal.Responses;

/// <summary>Planning basis version includes curriculum, learning dependencies, School evidence and current allocations.</summary>
public sealed record LearningPlan(
    Guid SchoolId,
    Guid ProgramVersionId,
    string Version,
    bool Complete,
    PlanningDemand[] Demands
);
