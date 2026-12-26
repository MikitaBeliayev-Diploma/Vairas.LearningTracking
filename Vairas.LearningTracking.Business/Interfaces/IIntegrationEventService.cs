namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The events of other services and the scheduled comparison with what those services hold.</summary>
public interface IIntegrationEventService
{
    Task ConsumeAsync(IntegrationMessage message, CancellationToken ct);

    Task ReconcileEnrollmentAsync(Guid school, Guid enrollment, CancellationToken ct);

    Task ReconcileLessonAsync(Guid school, Guid lesson, CancellationToken ct);
}
