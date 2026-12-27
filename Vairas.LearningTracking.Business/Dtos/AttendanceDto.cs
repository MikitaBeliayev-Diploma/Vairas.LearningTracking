namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Full immutable Present/Absent participant row.</summary>
public sealed record AttendanceDto(Guid EnrollmentId, Guid StudentId, Attendance Attendance);
