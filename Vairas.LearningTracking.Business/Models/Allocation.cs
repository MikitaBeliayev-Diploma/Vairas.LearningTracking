namespace Vairas.LearningTracking.Business.Models;

/// <summary>Existing allocation used only to avoid proposing the same curriculum demand twice.</summary>
public sealed record Allocation(
    Guid LessonId,
    TrainingKind Kind,
    Guid? EnrollmentId,
    Guid? GroupId,
    int Minutes,
    string Status
);
