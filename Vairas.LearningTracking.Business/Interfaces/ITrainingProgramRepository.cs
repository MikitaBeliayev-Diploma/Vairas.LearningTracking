namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>A training programme with its versions and everything a version consists of.</summary>
public interface ITrainingProgramRepository
{
    Task<TrainingProgram?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TrainingProgram>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<TrainingProgram>> ListByCategoryAsync(string categoryCode, CancellationToken ct);
    Task<TrainingProgramVersion?> FindVersionAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TrainingProgramVersion>> ListVersionsAsync(Guid programId, CancellationToken ct);
    Task<IReadOnlyList<TrainingProgramVersion>> ListPublishedVersionsAsync(
        IReadOnlyCollection<Guid> programIds,
        string pathwayCode,
        CancellationToken ct
    );
    Task<IReadOnlyList<TrainingTopic>> ListTopicsAsync(Guid programVersionId, CancellationToken ct);
    Task<IReadOnlyList<TrainingTopic>> ListTopicsByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<AssessmentDefinition?> FindDefinitionAsync(Guid id, CancellationToken ct);
    Task<AssessmentDefinition?> FindDefinitionByCodeAsync(Guid programId, string code, CancellationToken ct);
    Task<IReadOnlyList<AssessmentDefinition>> ListDefinitionsAsync(Guid programId, CancellationToken ct);
    Task<AssessmentDefinitionVersion?> FindDefinitionVersionAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AssessmentDefinitionVersion>> ListDefinitionVersionsAsync(
        Guid programVersionId,
        CancellationToken ct
    );

    /// <summary>The assessments a learner has to pass to complete the programme version.</summary>
    Task<IReadOnlyList<AssessmentDefinitionVersion>> ListRequiredDefinitionVersionsAsync(
        Guid programVersionId,
        CancellationToken ct
    );
    Task<IReadOnlyList<AssessmentTopic>> ListAssessmentTopicsAsync(Guid programVersionId, CancellationToken ct);
    Task<IReadOnlyList<AssessmentTopic>> ListAssessmentTopicsOfDefinitionAsync(
        Guid definitionVersionId,
        CancellationToken ct
    );
    Task<IReadOnlyList<AdmissionRequirement>> ListRequirementsAsync(Guid programVersionId, CancellationToken ct);
    Task<IReadOnlyList<AdmissionRequirement>> ListRequirementsOfDefinitionAsync(
        Guid definitionVersionId,
        CancellationToken ct
    );
    Task<IReadOnlyList<ProgramRuleSource>> ListRuleSourcesAsync(Guid programVersionId, CancellationToken ct);
    Task<IReadOnlyList<LessonPlanningPolicy>> ListPlanningPoliciesAsync(Guid programVersionId, CancellationToken ct);

    /// <summary>The checksum of the journal checklist as it was when a version that uses it was first published.</summary>
    Task<PolicyAttestation?> FindAttestationAsync(Guid checklistVersionId, CancellationToken ct);
    void Add(TrainingProgram program);
    void Add(TrainingProgramVersion version);
    void Add(TrainingTopic topic);
    void Add(ProgramRuleSource source);
    void Add(AssessmentDefinition definition);
    void Add(AssessmentDefinitionVersion definitionVersion);
    void Add(AssessmentTopic assessmentTopic);
    void Add(AdmissionRequirement requirement);
    void Add(LessonPlanningPolicy policy);
    void Add(PolicyAttestation attestation);

    /// <summary>Removes the topics, assessments, requirements, rule sources and planning policies of a draft version.</summary>
    Task RemoveCurriculumAsync(Guid programVersionId, CancellationToken ct);
}
