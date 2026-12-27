namespace Vairas.LearningTracking.Domain.Entities;

// Accepted implementation amendment. The policy is frozen with its programme version.
public sealed class LessonPlanningPolicy : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public TrainingKind Kind { get; set; }
    public int LessonMinutes { get; set; }
    public bool AllowShortFinalLesson { get; set; }
    public int MinimumFinalLessonMinutes { get; set; }
}
