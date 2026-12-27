namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Explicit session length and residual-minute policy; contains no inferred legal values.</summary>
public sealed record PlanningPolicyDto(
    TrainingKind Kind,
    int LessonMinutes,
    bool AllowShortFinalLesson,
    int MinimumFinalLessonMinutes
);
