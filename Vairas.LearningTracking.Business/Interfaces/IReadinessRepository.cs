namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The readiness of a learner for one final assessment: evaluations, their evidence and the decisions.</summary>
public interface IReadinessRepository
{
    Task<AssessmentReadiness?> FindAsync(Guid id, CancellationToken ct);
    Task<AssessmentReadiness?> FindByDefinitionAsync(Guid enrollmentId, Guid definitionVersionId, CancellationToken ct);
    Task<IReadOnlyList<AssessmentReadiness>> ListByEnrollmentAsync(Guid enrollmentId, CancellationToken ct);
    Task<ReadinessEvaluation?> FindEvaluationAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ReadinessRequirementResult>> ListRequirementResultsAsync(
        Guid evaluationId,
        CancellationToken ct
    );
    Task<ReadinessDecision?> FindDecisionAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ReadinessDecision>> ListDecisionsAsync(Guid enrollmentId, CancellationToken ct);
    Task<IReadOnlyList<ReadinessDecision>> ListDecisionsOfReadinessAsync(
        IReadOnlyCollection<Guid> readinessIds,
        CancellationToken ct
    );

    /// <summary>The approvals of the enrollment that have not been withdrawn.</summary>
    Task<IReadOnlyList<ReadinessDecision>> ListStandingApprovalsAsync(Guid enrollmentId, CancellationToken ct);

    /// <summary>The approvals of the whole school that have not been withdrawn.</summary>
    Task<IReadOnlyList<ReadinessDecision>> ListStandingApprovalsAsync(CancellationToken ct);
    void Add(AssessmentReadiness readiness);
    void Add(ReadinessEvaluation evaluation);
    void Add(ReadinessRequirementResult result);
    void Add(ReadinessEvidenceBasis basis);
    void Add(ReadinessDecision decision);
}
