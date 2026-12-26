namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The events of other services that were already processed.</summary>
public interface IInboxRepository
{
    Task<InboxMessage?> FindAsync(Guid eventId, CancellationToken ct);
    void Add(InboxMessage message);
}
