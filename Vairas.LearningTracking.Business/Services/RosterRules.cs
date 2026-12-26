namespace Vairas.LearningTracking.Business.Services;

public static class RosterRules
{
    public static void RequireSame(AttendanceDto[] attendance, GroupRoster roster, LessonSourceSnapshot source)
    {
        if (
            roster.SchoolId != source.SchoolId
            || roster.GroupId != source.GroupId
            || roster.MembershipVersion != source.MembershipRevision
            || roster.Participants is null
            || roster.Participants.Length == 0
            || attendance is null
            || attendance.Any(x => x is null || !Enum.IsDefined(x.Attendance))
            || attendance.Select(x => x.EnrollmentId).Distinct().Count() != attendance.Length
            || attendance.Select(x => x.StudentId).Distinct().Count() != attendance.Length
            || roster.Participants.Select(x => x.EnrollmentId).Distinct().Count() != roster.Participants.Length
            || !attendance
                .Select(x => (x.EnrollmentId, x.StudentId))
                .ToHashSet()
                .SetEquals(roster.Participants.Select(x => (x.EnrollmentId, x.StudentId)))
        )
        {
            throw new UnprocessableEntityException(FailureReasons.RosterMismatch);
        }
    }
}
