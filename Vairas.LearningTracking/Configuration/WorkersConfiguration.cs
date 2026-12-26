namespace Vairas.LearningTracking.Configuration;

public static class WorkersConfiguration
{
    /// <summary>The workers that publish and consume events and the one that compares retained state with its owners.</summary>
    public static IServiceCollection AddBackgroundWorkers(this IServiceCollection services)
    {
        services.AddSingleton<IEventSender, LearningEventSender>();
        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<InboxWorker>();
        services.AddHostedService<ReconciliationWorker>();
        return services;
    }
}
