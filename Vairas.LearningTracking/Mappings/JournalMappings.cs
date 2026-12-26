namespace Vairas.LearningTracking.Mappings;

/// <summary>
/// Between the HTTP contract and the business layer. A part of a request body that is missing stays missing: the
/// service answers such a request as not valid.
/// </summary>
public static class JournalMappings
{
    public static AttendanceDto ToDto(this AttendanceInput request)
    {
        return new(request.EnrollmentId, request.StudentId, request.Attendance);
    }

    public static AttendanceInput ToResponse(this AttendanceDto dto)
    {
        return new(dto.EnrollmentId, dto.StudentId, dto.Attendance);
    }

    public static LessonSourceSnapshotResult ToResponse(this LessonSourceSnapshotDto dto)
    {
        return new(
            dto.SourceSnapshotId,
            dto.LessonId,
            dto.LessonRevision,
            dto.Freshness,
            dto.PhysicallyCompleted,
            dto.ActualStart,
            dto.ActualEnd
        );
    }

    public static Participant ToResponse(this RosterParticipant model)
    {
        return new(model.EnrollmentId, model.StudentId);
    }

    public static ParticipantResponse ToResponse(this ParticipantResponseDto dto)
    {
        return new(dto.Role, dto.Response, dto.FactVersion);
    }

    public static PracticalFactsDto ToDto(this PracticalFactsRequest request)
    {
        return new(
            request.SchoolId,
            request.EnrollmentId,
            request.LessonId,
            request.ProgramVersionId,
            request.SourceSnapshotId,
            request.TrainingMinutes,
            request.DistanceKm,
            request.TopicIds,
            request.DurationExplanation,
            request.ExpectedRevision,
            request.CorrectionReason
        );
    }

    public static PracticalFactsRequest ToResponse(this PracticalFactsDto dto)
    {
        return new(
            dto.SchoolId,
            dto.EnrollmentId,
            dto.LessonId,
            dto.ProgramVersionId,
            dto.SourceSnapshotId,
            dto.TrainingMinutes,
            dto.DistanceKm,
            dto.TopicIds,
            dto.DurationExplanation,
            dto.ExpectedRevision,
            dto.CorrectionReason
        );
    }

    public static PracticalRecordResult ToResponse(this PracticalRecordDto dto)
    {
        return new(
            dto.RecordId,
            dto.EnrollmentId,
            dto.Revision,
            dto.FactVersion,
            dto.Status,
            dto.Facts.ToResponse(),
            dto.Responses.Select(x => x.ToResponse()).ToArray(),
            dto.CreditEligible
        );
    }

    public static Roster ToResponse(this GroupRoster model)
    {
        return new(
            model.GroupId,
            model.SchoolId,
            model.MembershipVersion,
            model.Participants.Select(x => x.ToResponse()).ToArray()
        );
    }

    public static TheoryFactsDto ToDto(this TheoryFactsRequest request)
    {
        return new(
            request.SchoolId,
            request.LessonId,
            request.SourceSnapshotId,
            request.TrainingMinutes,
            request.AttendanceRows?.Select(x => x.ToDto()).ToArray()!,
            request.DurationExplanation,
            request.ExpectedRevision,
            request.CorrectionReason
        );
    }

    public static TheoryFactsRequest ToResponse(this TheoryFactsDto dto)
    {
        return new(
            dto.SchoolId,
            dto.LessonId,
            dto.SourceSnapshotId,
            dto.TrainingMinutes,
            dto.AttendanceRows.Select(x => x.ToResponse()).ToArray(),
            dto.DurationExplanation,
            dto.ExpectedRevision,
            dto.CorrectionReason
        );
    }

    public static TheoryRecordResult ToResponse(this TheoryRecordDto dto)
    {
        return new(
            dto.RecordId,
            dto.Revision,
            dto.FactVersion,
            dto.Status,
            dto.Facts.ToResponse(),
            dto.ConfirmedBy,
            dto.ConfirmedAt,
            dto.SourceCurrent
        );
    }
}
