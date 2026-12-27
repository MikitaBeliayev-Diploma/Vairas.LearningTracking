namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class ReadinessRepository(LearningDbContext db) : IReadinessRepository
{
    public Task<AssessmentReadiness?> FindAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<AssessmentReadiness>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<AssessmentReadiness?> FindByDefinitionAsync(
        Guid enrollmentId,
        Guid definitionVersionId,
        CancellationToken ct
    )
    {
        return db.OfSchool<AssessmentReadiness>()
            .SingleOrDefaultAsync(
                x => x.EnrollmentId == enrollmentId && x.DefinitionVersionId == definitionVersionId,
                ct
            );
    }

    public async Task<IReadOnlyList<AssessmentReadiness>> ListByEnrollmentAsync(Guid enrollmentId, CancellationToken ct)
    {
        return await db.OfSchool<AssessmentReadiness>().Where(x => x.EnrollmentId == enrollmentId).ToArrayAsync(ct);
    }

    public Task<ReadinessEvaluation?> FindEvaluationAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<ReadinessEvaluation>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<ReadinessRequirementResult>> ListRequirementResultsAsync(
        Guid evaluationId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<ReadinessRequirementResult>()
            .Where(x => x.EvaluationId == evaluationId)
            .ToArrayAsync(ct);
    }

    public Task<ReadinessDecision?> FindDecisionAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<ReadinessDecision>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<ReadinessDecision>> ListDecisionsAsync(Guid enrollmentId, CancellationToken ct)
    {
        return await db.OfSchool<ReadinessDecision>().Where(x => x.EnrollmentId == enrollmentId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReadinessDecision>> ListDecisionsOfReadinessAsync(
        IReadOnlyCollection<Guid> readinessIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<ReadinessDecision>().Where(x => readinessIds.Contains(x.ReadinessId)).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReadinessDecision>> ListStandingApprovalsAsync(
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<ReadinessDecision>()
            .Where(x => x.EnrollmentId == enrollmentId && x.Decision == Decision.Approved && x.InvalidatedAt == null)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReadinessDecision>> ListStandingApprovalsAsync(CancellationToken ct)
    {
        return await db.OfSchool<ReadinessDecision>()
            .Where(x => x.Decision == Decision.Approved && x.InvalidatedAt == null)
            .ToArrayAsync(ct);
    }

    public void Add(AssessmentReadiness readiness)
    {
        db.AssessmentReadinesses.Add(readiness);
    }

    public void Add(ReadinessEvaluation evaluation)
    {
        db.ReadinessEvaluations.Add(evaluation);
    }

    public void Add(ReadinessRequirementResult result)
    {
        db.ReadinessRequirementResults.Add(result);
    }

    public void Add(ReadinessEvidenceBasis basis)
    {
        db.ReadinessEvidenceBases.Add(basis);
    }

    public void Add(ReadinessDecision decision)
    {
        db.ReadinessDecisions.Add(decision);
    }
}
