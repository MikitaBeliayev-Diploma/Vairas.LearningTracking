namespace Vairas.LearningTracking.Mappings;

/// <summary>
/// Between the HTTP contract and the business layer. A part of a request body that is missing stays missing: the
/// service answers such a request as not valid.
/// </summary>
public static class PlanningMappings
{
    public static AssessmentAllocationDto ToDto(this AssessmentAllocationRequest request)
    {
        return new(
            request.SchoolId,
            request.EnrollmentId,
            request.AssessmentDefinitionVersionId,
            request.ReadinessEvaluationId,
            request.TeacherId,
            request.BranchId,
            request.StartsAt,
            request.EndsAt,
            request.Reason,
            request.VehicleId
        );
    }

    public static AssessmentEvidence ToResponse(this AssessmentEvidenceDto dto)
    {
        return new(
            dto.SchoolId,
            dto.EnrollmentId,
            dto.AssessmentDefinitionVersionId,
            dto.ReadinessEvaluationId,
            dto.StudentId,
            dto.Kind,
            dto.Category,
            dto.Allowed,
            dto.LegalApplicabilityVerified,
            dto.ValidUntil
        );
    }

    public static CheckAssessmentEvidenceCommand ToCommand(this AssessmentEvidenceRequest request)
    {
        return new(request.Request?.ToDto()!, request.ActorUserId);
    }

    public static ConfirmedPracticalRecord ToResponse(this ConfirmedPracticalRecordDto dto)
    {
        return new(dto.RecordId, dto.Revision, dto.ActualMinutes);
    }

    public static ConfirmedPracticalRecordsResponse ToResponse(this ConfirmedPracticalRecordsDto dto)
    {
        return new(dto.EnrollmentId, dto.SnapshotVersion, dto.Records.Select(x => x.ToResponse()).ToArray());
    }

    public static DraftInputsDto ToDto(this DraftInputs request)
    {
        return new(
            request.SchoolId,
            request.ProgramVersionId,
            request.EnrollmentIds,
            request.GroupIds,
            request.TeacherIds,
            request.VehicleIds,
            request.PlanningStart,
            request.PlanningEnd,
            request.RuleVersionIds,
            request.Windows?.Select(x => x.ToDto()).ToArray(),
            request.Preferences,
            request.ExpectedRevision,
            request.Recurrences?.Select(x => x.ToDto()).ToArray()
        );
    }

    public static LearningPlan ToResponse(this LearningPlanDto dto)
    {
        return new(
            dto.SchoolId,
            dto.ProgramVersionId,
            dto.Version,
            dto.Complete,
            dto.Demands.Select(x => x.ToResponse()).ToArray()
        );
    }

    public static LessonOption ToResponse(this LessonOptionDto dto)
    {
        return new(
            dto.SchoolId,
            dto.BranchId,
            dto.TeacherId,
            dto.Category,
            dto.StartsAt,
            dto.EndsAt,
            dto.EnrollmentId,
            dto.StudentId,
            dto.VehicleId,
            dto.GroupId
        );
    }

    public static PlanningDemand ToResponse(this PlanningDemandDto dto)
    {
        return new(
            dto.DemandId,
            dto.Kind,
            dto.DurationMinutes,
            dto.Count,
            dto.Options.Select(x => x.ToResponse()).ToArray()
        );
    }

    public static BuildLearningPlanCommand ToCommand(this PlanningInputsRequest request)
    {
        return new(request.Inputs?.ToDto()!, request.ActorUserId);
    }

    public static CheckProgrammeApplicabilityCommand ToCommand(this ProgrammeApplicabilityRequest request)
    {
        return new(request.SchoolId, request.EnrollmentId, request.GroupId, request.ProgramVersionId);
    }

    public static ProgrammeApplicabilityResponse ToResponse(this ProgrammeApplicabilityDto dto)
    {
        return new(dto.Allowed, dto.SchoolId, dto.EnrollmentId, dto.GroupId, dto.ProgramVersionId, dto.ValidUntil);
    }

    public static RecurrenceDto ToDto(this RecurrenceInput request)
    {
        return new(
            request.Frequency,
            request.Interval,
            request.Weekdays,
            request.LocalStartTime,
            request.StartsOn,
            request.EndsOn,
            request.OccurrenceCount,
            request.DemandId
        );
    }

    public static TimeWindowDto ToDto(this TimeWindow request)
    {
        return new(request.StartsAt, request.EndsAt);
    }

    public static TrainingRequirementEvidence ToResponse(this TrainingRequirementEvidenceDto dto)
    {
        return new(dto.SchoolId, dto.EnrollmentId, dto.Kind, dto.Outstanding, dto.ValidUntil);
    }

    public static CheckTrainingRequirementCommand ToCommand(this TrainingRequirementRequest request)
    {
        return new(request.SchoolId, request.EnrollmentId, request.Kind, request.ActorUserId);
    }
}
