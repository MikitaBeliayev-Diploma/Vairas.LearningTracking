namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Immutable required demand and finite options in the requested resource and time domain.</summary>
public sealed record PlanningDemandDto(
    Guid DemandId,
    TrainingKind Kind,
    int DurationMinutes,
    int Count,
    LessonOptionDto[] Options
);
