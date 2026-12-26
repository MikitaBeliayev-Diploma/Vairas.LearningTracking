namespace Vairas.LearningTracking.Business.Mappings;

public static class LessonSourceMappings
{
    /// <summary>The facts of a lesson as the scheduling service reported them, as a new stored snapshot.</summary>
    public static LessonSourceSnapshot ToSnapshot(
        this TrainingSource source,
        DateTimeOffset capturedAt,
        Guid? eventId = null
    )
    {
        return new()
        {
            Id = Guid.NewGuid(),
            SchoolId = source.SchoolId,
            LessonId = source.LessonId,
            LessonRevision = source.LessonRevision,
            Kind = source.Kind,
            InstructorId = source.TeacherId,
            EnrollmentId = source.EnrollmentId,
            StudentId = source.StudentId,
            VehicleId = source.VehicleId,
            GroupId = source.GroupId,
            MembershipRevision = source.GroupMembershipRevision,
            ActualStart = source.ActualStart,
            ActualEnd = source.ActualEnd,
            PhysicallyCompleted = source.PhysicallyCompleted,
            SourceValid = source.SourceValid,
            CapturedAt = capturedAt,
            SourceEventId = eventId,
        };
    }
}
