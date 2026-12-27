namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class TrainingProgramRepository(LearningDbContext db) : ITrainingProgramRepository
{
    public Task<TrainingProgram?> FindAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<TrainingProgram>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<TrainingProgram>> ListAsync(CancellationToken ct)
    {
        return await db.OfSchool<TrainingProgram>().ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TrainingProgram>> ListByCategoryAsync(string categoryCode, CancellationToken ct)
    {
        return await db.OfSchool<TrainingProgram>().Where(x => x.CategoryCode == categoryCode).ToArrayAsync(ct);
    }

    public Task<TrainingProgramVersion?> FindVersionAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<TrainingProgramVersion>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<TrainingProgramVersion>> ListVersionsAsync(Guid programId, CancellationToken ct)
    {
        return await db.OfSchool<TrainingProgramVersion>().Where(x => x.ProgramId == programId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TrainingProgramVersion>> ListPublishedVersionsAsync(
        IReadOnlyCollection<Guid> programIds,
        string pathwayCode,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TrainingProgramVersion>()
            .Where(x =>
                programIds.Contains(x.ProgramId) && x.PathwayCode == pathwayCode && x.Status == ProgramStatus.Published
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TrainingTopic>> ListTopicsAsync(Guid programVersionId, CancellationToken ct)
    {
        return await db.OfSchool<TrainingTopic>().Where(x => x.ProgramVersionId == programVersionId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TrainingTopic>> ListTopicsByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TrainingTopic>().Where(x => ids.Contains(x.Id)).ToArrayAsync(ct);
    }

    public Task<AssessmentDefinition?> FindDefinitionAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<AssessmentDefinition>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<AssessmentDefinition?> FindDefinitionByCodeAsync(Guid programId, string code, CancellationToken ct)
    {
        return db.OfSchool<AssessmentDefinition>()
            .SingleOrDefaultAsync(x => x.ProgramId == programId && x.Code == code, ct);
    }

    public async Task<IReadOnlyList<AssessmentDefinition>> ListDefinitionsAsync(Guid programId, CancellationToken ct)
    {
        return await db.OfSchool<AssessmentDefinition>().Where(x => x.ProgramId == programId).ToArrayAsync(ct);
    }

    public Task<AssessmentDefinitionVersion?> FindDefinitionVersionAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<AssessmentDefinitionVersion>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<AssessmentDefinitionVersion>> ListDefinitionVersionsAsync(
        Guid programVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AssessmentDefinitionVersion>()
            .Where(x => x.ProgramVersionId == programVersionId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<AssessmentDefinitionVersion>> ListRequiredDefinitionVersionsAsync(
        Guid programVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AssessmentDefinitionVersion>()
            .Where(x => x.ProgramVersionId == programVersionId && x.RequiredForCompletion)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<AssessmentTopic>> ListAssessmentTopicsAsync(
        Guid programVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AssessmentTopic>().Where(x => x.ProgramVersionId == programVersionId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<AssessmentTopic>> ListAssessmentTopicsOfDefinitionAsync(
        Guid definitionVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AssessmentTopic>()
            .Where(x => x.DefinitionVersionId == definitionVersionId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<AdmissionRequirement>> ListRequirementsAsync(
        Guid programVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AdmissionRequirement>()
            .Where(x => x.ProgramVersionId == programVersionId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<AdmissionRequirement>> ListRequirementsOfDefinitionAsync(
        Guid definitionVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AdmissionRequirement>()
            .Where(x => x.DefinitionVersionId == definitionVersionId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ProgramRuleSource>> ListRuleSourcesAsync(
        Guid programVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<ProgramRuleSource>()
            .Where(x => x.ProgramVersionId == programVersionId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<LessonPlanningPolicy>> ListPlanningPoliciesAsync(
        Guid programVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<LessonPlanningPolicy>()
            .Where(x => x.ProgramVersionId == programVersionId)
            .ToArrayAsync(ct);
    }

    public Task<PolicyAttestation?> FindAttestationAsync(Guid checklistVersionId, CancellationToken ct)
    {
        return db.OfSchool<PolicyAttestation>().SingleOrDefaultAsync(x => x.Id == checklistVersionId, ct);
    }

    public void Add(TrainingProgram program)
    {
        db.TrainingPrograms.Add(program);
    }

    public void Add(TrainingProgramVersion version)
    {
        db.TrainingProgramVersions.Add(version);
    }

    public void Add(TrainingTopic topic)
    {
        db.TrainingTopics.Add(topic);
    }

    public void Add(ProgramRuleSource source)
    {
        db.ProgramRuleSources.Add(source);
    }

    public void Add(AssessmentDefinition definition)
    {
        db.AssessmentDefinitions.Add(definition);
    }

    public void Add(AssessmentDefinitionVersion definitionVersion)
    {
        db.AssessmentDefinitionVersions.Add(definitionVersion);
    }

    public void Add(AssessmentTopic assessmentTopic)
    {
        db.AssessmentTopics.Add(assessmentTopic);
    }

    public void Add(AdmissionRequirement requirement)
    {
        db.AdmissionRequirements.Add(requirement);
    }

    public void Add(LessonPlanningPolicy policy)
    {
        db.LessonPlanningPolicies.Add(policy);
    }

    public void Add(PolicyAttestation attestation)
    {
        db.PolicyAttestations.Add(attestation);
    }

    public async Task RemoveCurriculumAsync(Guid programVersionId, CancellationToken ct)
    {
        db.RemoveRange(await ListRequirementsAsync(programVersionId, ct));
        db.RemoveRange(await ListAssessmentTopicsAsync(programVersionId, ct));
        db.RemoveRange(await ListDefinitionVersionsAsync(programVersionId, ct));
        db.RemoveRange(await ListTopicsAsync(programVersionId, ct));
        db.RemoveRange(await ListRuleSourcesAsync(programVersionId, ct));
        db.RemoveRange(await ListPlanningPoliciesAsync(programVersionId, ct));
    }
}
