namespace Vairas.LearningTracking.Business.Services;

public sealed class ProgramVersionReader(ITrainingProgramRepository programRepository) : IProgramVersionReader
{
    public async Task<ProgramVersionResponse> ReadAsync(
        TrainingProgram p,
        TrainingProgramVersion v,
        CancellationToken ct
    )
    {
        var topics = await programRepository.ListTopicsAsync(v.Id, ct);
        var definitions = await programRepository.ListDefinitionVersionsAsync(v.Id, ct);
        var stable = await programRepository.ListDefinitionsAsync(p.Id, ct);
        var assessmentTopics = await programRepository.ListAssessmentTopicsAsync(v.Id, ct);
        var requirements = await programRepository.ListRequirementsAsync(v.Id, ct);
        var sources = await programRepository.ListRuleSourcesAsync(v.Id, ct);
        var planning = await programRepository.ListPlanningPoliciesAsync(v.Id, ct);
        var curriculum = new ProgramVersionRequest(
            p.SchoolId,
            p.Revision,
            v.PathwayCode,
            v.RequiredTheoryMinutes,
            v.RequiredPracticalMinutes,
            v.TheoryMinutesPerUnit,
            v.PracticalMinutesPerUnit,
            v.EffectiveFrom,
            v.EffectiveTo,
            v.JournalChecklistVersionId ?? Guid.Empty,
            topics
                .OrderBy(x => x.TopicKey)
                .Select(x => new TopicInput(x.Id, x.TopicKey, x.Name, x.Description))
                .ToArray(),
            definitions
                .OrderBy(x => x.Name)
                .Select(d => new DefinitionInput(
                    d.DefinitionId,
                    d.Id,
                    stable.Single(x => x.Id == d.DefinitionId).Code,
                    d.Name,
                    d.TrainingKind,
                    d.Stage,
                    d.MinimumMark,
                    d.MaximumMark,
                    d.PassingMark,
                    d.RequiredForCompletion,
                    assessmentTopics.Where(x => x.DefinitionVersionId == d.Id).Select(x => x.TopicId).Order().ToArray(),
                    requirements
                        .Where(x => x.DefinitionVersionId == d.Id)
                        .OrderBy(x => x.Code)
                        .Select(x => new RequirementInput(
                            x.Id,
                            x.Code,
                            x.Kind,
                            x.MinimumMinutes,
                            x.PrerequisiteDefinitionVersionId,
                            x.MinimumMark
                        ))
                        .ToArray()
                ))
                .ToArray(),
            sources
                .OrderBy(x => x.RuleCode)
                .Select(x => new RuleSourceInput(
                    x.Id,
                    x.RuleCode,
                    x.SourceUri,
                    x.SourceEdition,
                    x.Applicability,
                    x.EffectiveFrom,
                    x.EffectiveTo,
                    x.UnitDescription,
                    x.VerifiedAt is not null
                ))
                .ToArray(),
            planning
                .OrderBy(x => x.Kind)
                .Select(x => new PlanningPolicyInput(
                    x.Kind,
                    x.LessonMinutes,
                    x.AllowShortFinalLesson,
                    x.MinimumFinalLessonMinutes
                ))
                .ToArray()
        );
        return new(v.Id, p.Id, p.SchoolId, v.Version, v.Status, p.Revision, curriculum);
    }
}
