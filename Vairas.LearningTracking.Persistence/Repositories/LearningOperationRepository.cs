namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class LearningOperationRepository(LearningDbContext db) : ILearningOperationRepository
{
    public Task<LearningOperation?> FindAsync(Guid operationId, CancellationToken ct)
    {
        return db.OfSchool<LearningOperation>().SingleOrDefaultAsync(x => x.Id == operationId, ct);
    }

    public void Add(LearningOperation operation)
    {
        db.LearningOperations.Add(operation);
    }
}
