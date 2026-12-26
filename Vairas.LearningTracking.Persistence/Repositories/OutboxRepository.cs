namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class OutboxRepository(LearningDbContext db) : IOutboxRepository
{
    public void Add(OutboxMessage message)
    {
        db.OutboxMessages.Add(message);
    }
}
