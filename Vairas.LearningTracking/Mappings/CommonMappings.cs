namespace Vairas.LearningTracking.Mappings;

/// <summary>
/// Between the HTTP contract and the business layer. A part of a request body that is missing stays missing: the
/// service answers such a request as not valid.
/// </summary>
public static class CommonMappings
{
    public static AssessmentDefinitionDto ToDto(this DefinitionInput request)
    {
        return new(
            request.DefinitionId,
            request.DefinitionVersionId,
            request.Code,
            request.Name,
            request.TrainingKind,
            request.Stage,
            request.MinimumMark,
            request.MaximumMark,
            request.PassingMark,
            request.RequiredForCompletion,
            request.TopicIds,
            request.Requirements?.Select(x => x.ToDto()).ToArray()!
        );
    }

    public static DefinitionInput ToResponse(this AssessmentDefinitionDto dto)
    {
        return new(
            dto.DefinitionId,
            dto.DefinitionVersionId,
            dto.Code,
            dto.Name,
            dto.TrainingKind,
            dto.Stage,
            dto.MinimumMark,
            dto.MaximumMark,
            dto.PassingMark,
            dto.RequiredForCompletion,
            dto.TopicIds,
            dto.Requirements.Select(x => x.ToResponse()).ToArray()
        );
    }

    public static EvidenceCheckResult ToResponse(this EvidenceCheckDto dto)
    {
        return new(dto.Code, dto.Field, dto.Scope, dto.EvidenceItemId, dto.Outcome, dto.Explanation);
    }

    public static EvidenceResponse ToResponse(this TrainingEvidenceDto dto)
    {
        return new(
            dto.SnapshotId,
            dto.EnrollmentId,
            dto.ProgramVersionId,
            dto.Kind,
            dto.Status,
            dto.DependencyRevision,
            dto.ChecklistVersionId,
            dto.Current,
            dto.Checks.Select(x => x.ToResponse()).ToArray(),
            dto.SchoolId
        );
    }

    public static AdmissionRequirementDto ToDto(this RequirementInput request)
    {
        return new(
            request.RequirementId,
            request.Code,
            request.Kind,
            request.MinimumMinutes,
            request.PrerequisiteDefinitionVersionId,
            request.MinimumMark
        );
    }

    public static RequirementInput ToResponse(this AdmissionRequirementDto dto)
    {
        return new(
            dto.RequirementId,
            dto.Code,
            dto.Kind,
            dto.MinimumMinutes,
            dto.PrerequisiteDefinitionVersionId,
            dto.MinimumMark
        );
    }

    public static TopicDto ToDto(this TopicInput request)
    {
        return new(request.TopicId, request.Key, request.Name, request.Description);
    }

    public static TopicInput ToResponse(this TopicDto dto)
    {
        return new(dto.TopicId, dto.Key, dto.Name, dto.Description);
    }
}
