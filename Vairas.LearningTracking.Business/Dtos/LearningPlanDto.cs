namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Planning basis version includes curriculum, learning dependencies, School evidence and current allocations.</summary>
public sealed record LearningPlanDto(
    Guid SchoolId,
    Guid ProgramVersionId,
    string Version,
    bool Complete,
    PlanningDemandDto[] Demands
);
