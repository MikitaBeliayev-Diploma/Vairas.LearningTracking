namespace Vairas.LearningTracking.Business.Constants;

/// <summary>The events of other services this one consumes.</summary>
public static class IncomingEventTypes
{
    // Scheduling
    public const string LessonCompleted = "LessonCompleted";
    public const string LessonParticipantsChanged = "LessonParticipantsChanged";

    // School Management
    public const string StudentEnrollmentStarted = "StudentEnrollmentStarted";
    public const string StudentEnrollmentCompleted = "StudentEnrollmentCompleted";
    public const string StudentEnrollmentEnded = "StudentEnrollmentEnded";
    public const string SchoolLearningAuthorityChanged = "SchoolLearningAuthorityChanged";
}
