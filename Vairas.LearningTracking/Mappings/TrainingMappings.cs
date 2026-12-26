namespace Vairas.LearningTracking.Mappings;

/// <summary>
/// Between the HTTP contract and the business layer. A part of a request body that is missing stays missing: the
/// service answers such a request as not valid.
/// </summary>
public static class TrainingMappings
{
    public static AssessmentResponse ToResponse(this AssessmentDto dto)
    {
        return new(
            dto.AssessmentId,
            dto.ResultVersionId,
            dto.EnrollmentId,
            dto.AssessmentDefinitionVersionId,
            dto.AttemptNumber,
            dto.Revision,
            dto.Version,
            dto.Mark,
            dto.Outcome,
            dto.Status,
            dto.AssessedAt,
            dto.ReadinessDecisionId,
            dto.ReadinessInvalidatedAt,
            dto.ReviewedInvalidationAt
        );
    }

    public static RecordAssessmentResultCommand ToCommand(this AssessmentResultRequest request)
    {
        return new(
            request.SchoolId,
            request.EnrollmentId,
            request.AssessmentDefinitionVersionId,
            request.Mark,
            request.AssessedAt,
            request.ReadinessDecisionId,
            request.AppointmentId,
            request.Comment,
            request.TopicMarks?.Select(x => x.ToDto()).ToArray()
        );
    }

    public static AssessmentVersionHistory ToResponse(this AssessmentVersionDto dto)
    {
        return new(
            dto.ResultVersionId,
            dto.Version,
            dto.Current,
            dto.Mark,
            dto.Outcome,
            dto.StoredStatus,
            dto.CurrentValidity,
            dto.AssessedAt,
            dto.RecordedAt,
            dto.RecordedBy,
            dto.CorrectionReason,
            dto.ReviewedInvalidationAt,
            dto.TopicMarks.Select(x => x.ToResponse()).ToArray()
        );
    }

    public static CorrectAssessmentCommand ToCommand(this CorrectAssessmentRequest request)
    {
        return new(
            request.ExpectedRevision,
            request.Mark,
            request.Status,
            request.CorrectionReason,
            request.ReviewedInvalidationAt,
            request.Comment,
            request.TopicMarks?.Select(x => x.ToDto()).ToArray()
        );
    }

    public static EvaluateReadinessCommand ToCommand(this EvaluateReadinessRequest request)
    {
        return new(request.AssessmentDefinitionVersionId);
    }

    public static PrepareEvidenceCommand ToCommand(this PrepareEvidenceRequest request)
    {
        return new(request.Kind);
    }

    public static ProgressResponse ToResponse(this ProgressDto dto)
    {
        return new(
            dto.EnrollmentId,
            dto.TheoryMinutes,
            dto.PracticalMinutes,
            dto.Percent,
            dto.OutstandingRequirements,
            dto.PendingRecordCount,
            dto.DisputedRecordCount,
            dto.TheoryDeficitMinutes,
            dto.PracticalDeficitMinutes,
            dto.DependencyRevision,
            dto.SourcesVerified,
            dto.State,
            dto.ProgramVersionId,
            dto.ProgramVersion
        );
    }

    public static ReadinessDecisionHistoryItem ToResponse(this ReadinessDecisionDto dto)
    {
        return new(
            dto.DecisionId,
            dto.ReadinessId,
            dto.DefinitionVersionId,
            dto.ProgramVersionId,
            dto.EvaluationId,
            dto.Decision,
            dto.Reason,
            dto.ActorId,
            dto.DecidedAt,
            dto.AuthorityBasis,
            dto.Current,
            dto.InvalidatedAt,
            dto.InvalidationReason
        );
    }

    public static DecideReadinessCommand ToCommand(this ReadinessDecisionRequest request)
    {
        return new(request.EvaluationId, request.Decision, request.Reason, request.ExpectedRevision);
    }

    public static ReadinessResponse ToResponse(this ReadinessDto dto)
    {
        return new(
            dto.EvaluationId,
            dto.ReadinessId,
            dto.EnrollmentId,
            dto.AssessmentDefinitionVersionId,
            dto.Revision,
            dto.FormalStatus,
            dto.Status,
            dto.Requirements.Select(x => x.ToResponse()).ToArray(),
            dto.DecisionId,
            dto.Decision,
            dto.Invalidated,
            dto.DecisionInvalidatedAt
        );
    }

    public static ReportingDeclarationDetail ToResponse(this ReportingDeclarationDetailDto dto)
    {
        return new(dto.DeclarationId, dto.SnapshotId, dto.ActorUserId, dto.DeclaredAt, dto.Statement);
    }

    public static DeclareReportingCommand ToCommand(this ReportingDeclarationRequest request)
    {
        return new(request.SnapshotId, request.Statement);
    }

    public static ReportingDeclarationResponse ToResponse(this ReportingDeclarationDto dto)
    {
        return new(dto.DeclarationId, dto.SnapshotId, dto.DeclaredAt);
    }

    public static RequirementResult ToResponse(this RequirementCheckDto dto)
    {
        return new(dto.RequirementId, dto.Status, dto.ObservedMinutes, dto.ObservedMark, dto.Explanation);
    }

    public static StartTrainingCommand ToCommand(this StartTrainingRequest request)
    {
        return new(request.SchoolId, request.EnrollmentId, request.ProgramVersionId);
    }

    public static TopicMarkDto ToDto(this TopicMarkInput request)
    {
        return new(request.AssessmentTopicId, request.Mark, request.Comment);
    }

    public static TopicMarkInput ToResponse(this TopicMarkDto dto)
    {
        return new(dto.AssessmentTopicId, dto.Mark, dto.Comment);
    }

    public static TrainingEnrollmentResponse ToResponse(this TrainingEnrollmentDto dto)
    {
        return new(dto.EnrollmentId, dto.SchoolId, dto.StudentId, dto.ProgramVersionId, dto.DependencyRevision);
    }
}
