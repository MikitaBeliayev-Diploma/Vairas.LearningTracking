namespace Vairas.LearningTracking.Mappings;

/// <summary>
/// Between the HTTP contract and the business layer. A part of a request body that is missing stays missing: the
/// service answers such a request as not valid.
/// </summary>
public static class ProgramMappings
{
    public static CreateProgramCommand ToCommand(this CreateProgramRequest request)
    {
        return new(request.SchoolId, request.CategoryCode, request.Name);
    }

    public static PlanningPolicyDto ToDto(this PlanningPolicyInput request)
    {
        return new(
            request.Kind,
            request.LessonMinutes,
            request.AllowShortFinalLesson,
            request.MinimumFinalLessonMinutes
        );
    }

    public static PlanningPolicyInput ToResponse(this PlanningPolicyDto dto)
    {
        return new(dto.Kind, dto.LessonMinutes, dto.AllowShortFinalLesson, dto.MinimumFinalLessonMinutes);
    }

    public static ProgramResponse ToResponse(this ProgramDto dto)
    {
        return new(dto.ProgramId, dto.SchoolId, dto.CategoryCode, dto.Name, dto.Revision);
    }

    public static SaveProgramVersionCommand ToCommand(this ProgramVersionRequest request)
    {
        return new(
            request.SchoolId,
            request.ExpectedRevision,
            request.PathwayCode,
            request.RequiredTheoryMinutes,
            request.RequiredPracticalMinutes,
            request.TheoryMinutesPerUnit,
            request.PracticalMinutesPerUnit,
            request.EffectiveFrom,
            request.EffectiveTo,
            request.ChecklistVersionId,
            request.Topics?.Select(x => x.ToDto()).ToArray()!,
            request.Assessments?.Select(x => x.ToDto()).ToArray()!,
            request.Sources?.Select(x => x.ToDto()).ToArray()!,
            request.PlanningPolicies?.Select(x => x.ToDto()).ToArray()!
        );
    }

    public static ProgramVersionRequest ToResponse(this SaveProgramVersionCommand model)
    {
        return new(
            model.SchoolId,
            model.ExpectedRevision,
            model.PathwayCode,
            model.RequiredTheoryMinutes,
            model.RequiredPracticalMinutes,
            model.TheoryMinutesPerUnit,
            model.PracticalMinutesPerUnit,
            model.EffectiveFrom,
            model.EffectiveTo,
            model.ChecklistVersionId,
            model.Topics.Select(x => x.ToResponse()).ToArray(),
            model.Assessments.Select(x => x.ToResponse()).ToArray(),
            model.Sources.Select(x => x.ToResponse()).ToArray(),
            model.PlanningPolicies.Select(x => x.ToResponse()).ToArray()
        );
    }

    public static ProgramVersionResponse ToResponse(this ProgramVersionDto dto)
    {
        return new(
            dto.ProgramVersionId,
            dto.ProgramId,
            dto.SchoolId,
            dto.Version,
            dto.Status,
            dto.Revision,
            dto.Curriculum.ToResponse()
        );
    }

    public static ChangeProgramVersionStatusCommand ToCommand(this RevisionRequest request)
    {
        return new(request.ExpectedRevision, request.Reason);
    }

    public static RuleSourceDto ToDto(this RuleSourceInput request)
    {
        return new(
            request.SourceId,
            request.RuleCode,
            request.SourceUri,
            request.Edition,
            request.Applicability,
            request.EffectiveFrom,
            request.EffectiveTo,
            request.UnitDescription,
            request.Verified
        );
    }

    public static RuleSourceInput ToResponse(this RuleSourceDto dto)
    {
        return new(
            dto.SourceId,
            dto.RuleCode,
            dto.SourceUri,
            dto.Edition,
            dto.Applicability,
            dto.EffectiveFrom,
            dto.EffectiveTo,
            dto.UnitDescription,
            dto.Verified
        );
    }
}
