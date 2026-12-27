namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class InboxRepository(LearningDbContext db) : IInboxRepository
{
    public Task<InboxMessage?> FindAsync(Guid eventId, CancellationToken ct)
    {
        return db.OfSchool<InboxMessage>().SingleOrDefaultAsync(x => x.Id == eventId, ct);
    }

    public void Add(InboxMessage message)
    {
        db.InboxMessages.Add(message);
    }
}
