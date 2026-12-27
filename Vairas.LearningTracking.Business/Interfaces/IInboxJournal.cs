namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Remembers which events of other services were processed, so that a redelivered one changes nothing.</summary>
public interface IInboxJournal
{
    Task<bool> ReceivedAsync(IntegrationMessage m, CancellationToken ct);

    void Accept(IntegrationMessage m);
}
