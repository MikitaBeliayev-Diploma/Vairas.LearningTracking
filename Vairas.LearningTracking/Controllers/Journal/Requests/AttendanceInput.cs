namespace Vairas.LearningTracking.Controllers.Journal.Requests;

/// <summary>Full immutable Present/Absent participant row.</summary>
public sealed record AttendanceInput(Guid EnrollmentId, Guid StudentId, Attendance Attendance);
