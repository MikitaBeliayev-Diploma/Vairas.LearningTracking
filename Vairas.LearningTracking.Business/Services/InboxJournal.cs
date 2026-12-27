namespace Vairas.LearningTracking.Business.Services;

public sealed class InboxJournal(IInboxRepository inboxRepository, TimeProvider clock) : IInboxJournal
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private static string MessageFingerprint(IntegrationMessage m)
    {
        return Wire.Hash(Wire.Save(m with { CorrelationId = "" }));
    }

    public async Task<bool> ReceivedAsync(IntegrationMessage m, CancellationToken ct)
    {
        var prior = await inboxRepository.FindAsync(m.EventId, ct);
        if (prior is null)
        {
            return false;
        }

        if (prior.Fingerprint != MessageFingerprint(m))
        {
            throw new ConflictException(FailureReasons.EventIdReused);
        }

        return true;
    }

    public void Accept(IntegrationMessage m)
    {
        inboxRepository.Add(
            new InboxMessage
            {
                Id = m.EventId,
                SchoolId = m.SchoolId,
                Producer = m.Producer,
                EventType = m.EventType,
                AggregateId = m.AggregateId,
                AggregateVersion = m.AggregateVersion,
                Fingerprint = MessageFingerprint(m),
                ProcessedAt = Now,
            }
        );
    }
}
