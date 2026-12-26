namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The journal of applied commands: one row per Idempotency-Key with the answer that was given.</summary>
public interface ILearningOperationRepository
{
    Task<LearningOperation?> FindAsync(Guid operationId, CancellationToken ct);
    void Add(LearningOperation operation);
}
