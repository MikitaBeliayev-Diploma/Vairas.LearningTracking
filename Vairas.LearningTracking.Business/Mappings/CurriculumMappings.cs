namespace Vairas.LearningTracking.Business.Mappings;

/// <summary>The rows of a programme version's curriculum, as an administrator's draft describes them.</summary>
public static class CurriculumMappings
{
    public static TrainingTopic ToTopic(TopicDto topic, TrainingProgramVersion version)
    {
        return new TrainingTopic
        {
            Id = topic.TopicId,
            SchoolId = version.SchoolId,
            ProgramVersionId = version.Id,
            TopicKey = topic.Key,
            Name = topic.Name,
            Description = topic.Description,
        };
    }

    public static ProgramRuleSource ToRuleSource(
        RuleSourceDto source,
        TrainingProgramVersion version,
        Guid? verifiedBy,
        DateTimeOffset? verifiedAt
    )
    {
        return new ProgramRuleSource
        {
            Id = source.SourceId,
            SchoolId = version.SchoolId,
            ProgramVersionId = version.Id,
            RuleCode = source.RuleCode,
            SourceUri = source.SourceUri,
            SourceEdition = source.Edition,
            Applicability = source.Applicability,
            UnitDescription = source.UnitDescription,
            EffectiveFrom = source.EffectiveFrom,
            EffectiveTo = source.EffectiveTo,
            VerifiedBy = verifiedBy,
            VerifiedAt = verifiedAt,
        };
    }

    public static AssessmentDefinition ToDefinition(AssessmentDefinitionDto definition, TrainingProgramVersion version)
    {
        return new AssessmentDefinition
        {
            Id = definition.DefinitionId,
            SchoolId = version.SchoolId,
            ProgramId = version.ProgramId,
            Code = definition.Code,
        };
    }

    public static AssessmentDefinitionVersion ToDefinitionVersion(
        AssessmentDefinitionDto definition,
        TrainingProgramVersion version
    )
    {
        return new AssessmentDefinitionVersion
        {
            Id = definition.DefinitionVersionId,
            SchoolId = version.SchoolId,
            ProgramId = version.ProgramId,
            ProgramVersionId = version.Id,
            DefinitionId = definition.DefinitionId,
            Name = definition.Name,
            TrainingKind = definition.TrainingKind,
            Stage = definition.Stage,
            MinimumMark = definition.MinimumMark,
            MaximumMark = definition.MaximumMark,
            PassingMark = definition.PassingMark,
            RequiredForCompletion = definition.RequiredForCompletion,
        };
    }

    public static AssessmentTopic ToAssessmentTopic(
        Guid topicId,
        AssessmentDefinitionDto definition,
        TrainingProgramVersion version
    )
    {
        return new AssessmentTopic
        {
            Id = Guid.NewGuid(),
            SchoolId = version.SchoolId,
            ProgramVersionId = version.Id,
            DefinitionVersionId = definition.DefinitionVersionId,
            TopicId = topicId,
        };
    }

    public static AdmissionRequirement ToRequirement(
        AdmissionRequirementDto requirement,
        AssessmentDefinitionDto definition,
        TrainingProgramVersion version
    )
    {
        return new AdmissionRequirement
        {
            Id = requirement.RequirementId,
            SchoolId = version.SchoolId,
            ProgramVersionId = version.Id,
            DefinitionVersionId = definition.DefinitionVersionId,
            Code = requirement.Code,
            Kind = requirement.Kind,
            MinimumMinutes = requirement.MinimumMinutes,
            MinimumMark = requirement.MinimumMark,
            PrerequisiteDefinitionVersionId = requirement.PrerequisiteDefinitionVersionId,
        };
    }

    public static LessonPlanningPolicy ToPlanningPolicy(PlanningPolicyDto policy, TrainingProgramVersion version)
    {
        return new LessonPlanningPolicy
        {
            Id = Guid.NewGuid(),
            SchoolId = version.SchoolId,
            ProgramVersionId = version.Id,
            Kind = policy.Kind,
            LessonMinutes = policy.LessonMinutes,
            AllowShortFinalLesson = policy.AllowShortFinalLesson,
            MinimumFinalLessonMinutes = policy.MinimumFinalLessonMinutes,
        };
    }
}
