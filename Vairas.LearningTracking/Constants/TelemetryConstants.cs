namespace Vairas.LearningTracking.Constants;

/// <summary>Names under which the service reports traces and metrics.</summary>
public static class TelemetryConstants
{
    public const string ServiceName = "Vairas.LearningTracking";
    public const string MeterName = "Vairas.LearningTracking";
    public const string ServiceBusSource = "Azure.Messaging.ServiceBus.*";

    public const string OutboxPublishedCounter = "learning.outbox.published";
    public const string OutboxFailuresCounter = "learning.outbox.failures";
}
