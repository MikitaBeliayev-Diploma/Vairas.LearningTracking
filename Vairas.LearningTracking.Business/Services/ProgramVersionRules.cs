namespace Vairas.LearningTracking.Business.Services;

public static class ProgramVersionRules
{
    public static void Validate(SaveProgramVersionCommand r)
    {
        InputRules.RequireText(r.PathwayCode, 80);
        InputRules.RequireId(r.ChecklistVersionId);
        if (
            r.Topics is null
            || r.Assessments is null
            || r.Sources is null
            || r.PlanningPolicies is null
            || r.Topics.Length > 500
            || r.Assessments.Length > 100
            || r.Sources.Length > 100
            || r.PlanningPolicies.Length != 2
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        if (
            r.Topics.Any(x => x is null)
            || r.Assessments.Any(x => x is null || x.Requirements is null || x.TopicIds is null)
            || r.Sources.Any(x => x is null)
            || r.PlanningPolicies.Any(x => x is null)
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        if (
            r.Topics.Select(x => x.TopicId).Distinct().Count() != r.Topics.Length
            || r.Topics.Select(x => x.Key).Distinct().Count() != r.Topics.Length
            || r.Assessments.Select(x => x.DefinitionVersionId).Distinct().Count() != r.Assessments.Length
            || r.Assessments.Select(x => x.Code).Distinct().Count() != r.Assessments.Length
            || r.Sources.Select(x => x.SourceId).Distinct().Count() != r.Sources.Length
            || r.PlanningPolicies.Select(x => x.Kind).Distinct().Count() != 2
        )
        {
            throw new BadRequestException(FailureReasons.DuplicateCurriculumIdentity);
        }

        foreach (var t in r.Topics)
        {
            InputRules.RequireId(t.TopicId);
            InputRules.RequireText(t.Key, 80);
            InputRules.RequireText(t.Name, 200);
        }
        foreach (var d in r.Assessments)
        {
            InputRules.RequireId(d.DefinitionId);
            InputRules.RequireId(d.DefinitionVersionId);
            InputRules.RequireText(d.Code, 80);
            InputRules.RequireText(d.Name, 200);
            if (
                !Enum.IsDefined(d.TrainingKind)
                || !Enum.IsDefined(d.Stage)
                || d.TopicIds.Any(x => !r.Topics.Any(t => t.TopicId == x))
                || d.TopicIds.Distinct().Count() != d.TopicIds.Length
                || d.Requirements.Length > 100
            )
            {
                throw new BadRequestException(FailureReasons.ValidationFailed);
            }

            if (
                d.Requirements.Any(x => x is null)
                || d.Requirements.Select(x => x.Code).Distinct().Count() != d.Requirements.Length
            )
            {
                throw new BadRequestException(FailureReasons.ValidationFailed);
            }

            foreach (var requirement in d.Requirements)
            {
                InputRules.RequireId(requirement.RequirementId);
                InputRules.RequireText(requirement.Code, 80);
            }
        }
        foreach (var source in r.Sources)
        {
            InputRules.RequireId(source.SourceId);
            InputRules.RequireText(source.RuleCode, 80);
            InputRules.RequireText(source.SourceUri, 2000);
            InputRules.RequireText(source.Edition, 200);
            InputRules.RequireText(source.Applicability);
            InputRules.RequireText(source.UnitDescription, 120);
        }
    }
}
