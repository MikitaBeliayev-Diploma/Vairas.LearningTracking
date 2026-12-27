namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TheoryAttendance : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid RecordVersionId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid StudentId { get; init; }
    public Attendance Attendance { get; set; }
}
