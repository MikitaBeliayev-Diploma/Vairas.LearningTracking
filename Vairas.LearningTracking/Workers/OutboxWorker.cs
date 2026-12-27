namespace Vairas.LearningTracking.Workers;

/// <summary>Publishes the events the service has recorded, one at a time, each under a lease no other worker holds.</summary>
public sealed class OutboxWorker(
    IServiceScopeFactory scopes,
    IOptions<ServiceBusOptions> optionsSettings,
    ILogger<OutboxWorker> logger
) : BackgroundService
{
    private static readonly TimeSpan PauseWhenEmpty = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromSeconds(5);
    private static readonly Meter Meter = new(TelemetryConstants.MeterName);
    private static readonly Counter<long> Published = Meter.CreateCounter<long>(
        TelemetryConstants.OutboxPublishedCounter
    );
    private static readonly Counter<long> Failed = Meter.CreateCounter<long>(TelemetryConstants.OutboxFailuresCounter);

    private readonly ServiceBusOptions options = optionsSettings.Value;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!options.Enabled)
        {
            return;
        }

        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (!await PublishNextAsync(ct))
                {
                    await Task.Delay(PauseWhenEmpty, ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception e)
            {
                logger.LogError(e, "Outbox persistence failed");
                await Task.Delay(PauseAfterFailure, ct);
            }
        }
    }

    /// <summary>Returns false when there was nothing to publish.</summary>
    private async Task<bool> PublishNextAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var deliveries = scope.ServiceProvider.GetRequiredService<IOutboxDeliveryRepository>();
        var message = await deliveries.ClaimAsync(ct);
        if (message is null)
        {
            return false;
        }

        var sent = false;
        try
        {
            await scope.ServiceProvider.GetRequiredService<IEventSender>().SendAsync(message, ct);
            Published.Add(1);
            sent = true;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            Failed.Add(1);
            logger.LogWarning(e, "Learning event send failed");
        }

        await deliveries.FinishAsync(message.Id, message.LeaseId!.Value, sent, ct);
        return true;
    }
}
