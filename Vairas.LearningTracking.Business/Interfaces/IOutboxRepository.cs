namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The events of this service that wait to be sent. A row is written in the transaction of its change.</summary>
public interface IOutboxRepository
{
    void Add(OutboxMessage message);
}
