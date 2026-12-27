namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Complete editable programme draft. Published content can only be changed in a new version.</summary>
public sealed record SaveProgramVersionCommand(
    Guid SchoolId,
    long ExpectedRevision,
    string PathwayCode,
    int RequiredTheoryMinutes,
    int RequiredPracticalMinutes,
    int TheoryMinutesPerUnit,
    int PracticalMinutesPerUnit,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    Guid ChecklistVersionId,
    TopicDto[] Topics,
    AssessmentDefinitionDto[] Assessments,
    RuleSourceDto[] Sources,
    PlanningPolicyDto[] PlanningPolicies
);
