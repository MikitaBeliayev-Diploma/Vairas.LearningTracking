namespace Vairas.LearningTracking.Business.Models;

/// <summary>A lesson whose retained source is due to be compared with Scheduling again.</summary>
public sealed record LessonSourceReference(Guid SchoolId, Guid LessonId);
