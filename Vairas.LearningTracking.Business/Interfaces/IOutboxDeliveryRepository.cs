namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>
/// The queue of the delivery worker. It reads the events of every school, so it connects with its own database role
/// and outside the transaction of a school.
/// </summary>
public interface IOutboxDeliveryRepository
{
    /// <summary>Takes the oldest event that is due and not held by another worker, for thirty seconds.</summary>
    Task<OutboxMessage?> ClaimAsync(CancellationToken ct);

    /// <summary>Marks the claimed event as sent, or schedules the next attempt. A lost claim changes nothing.</summary>
    Task FinishAsync(Guid id, Guid lease, bool sent, CancellationToken ct);
}
