namespace Vairas.LearningTracking.Business.Events;

/// <summary>
/// Turns an event into the row that waits in the outbox. The payload is stored as it will be sent: the property names
/// and their order are the contract with the services that read it.
/// </summary>
public static class LearningEvents
{
    public static OutboxMessage Create<TPayload>(
        Guid schoolId,
        Guid aggregateId,
        long aggregateVersion,
        string eventType,
        TPayload payload,
        LearningActor actor,
        DateTimeOffset now
    )
    {
        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            SchoolId = schoolId,
            AggregateId = aggregateId,
            AggregateVersion = aggregateVersion,
            EventType = eventType,
            Payload = Wire.Save(payload),
            CorrelationId = actor.CorrelationId,
            OccurredAt = now,
            NextAttemptAt = now,
        };
    }
}
