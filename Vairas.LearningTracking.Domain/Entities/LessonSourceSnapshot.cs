namespace Vairas.LearningTracking.Domain.Entities;

public sealed class LessonSourceSnapshot : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid LessonId { get; init; }
    public int LessonRevision { get; set; }
    public TrainingKind Kind { get; set; }
    public required Guid InstructorId { get; init; }
    public Guid? EnrollmentId { get; set; }
    public Guid? StudentId { get; set; }
    public Guid? VehicleId { get; set; }
    public Guid? GroupId { get; set; }
    public long? MembershipRevision { get; set; }
    public DateTimeOffset? ActualStart { get; set; }
    public DateTimeOffset? ActualEnd { get; set; }
    public bool PhysicallyCompleted { get; set; }
    public bool SourceValid { get; set; }
    public DateTimeOffset CapturedAt { get; set; }
    public Guid? SourceEventId { get; set; }
}
