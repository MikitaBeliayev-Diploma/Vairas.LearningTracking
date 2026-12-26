namespace Vairas.LearningTracking.Configuration;

public static class HttpClientsConfiguration
{
    /// <summary>
    /// Registers the clients of the other Vairas services. They share one named HTTP client, so the timeout and the
    /// correlation header are set once.
    /// </summary>
    public static IServiceCollection AddDependencyHttpClients(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<DependencyCorrelationHandler>();
        services.AddSingleton<IWorkloadTokenProvider, WorkloadTokenProvider>();
        services
            .AddHttpClient(IntegrationConstants.DependenciesClientName, http =>
                http.Timeout = IntegrationConstants.DependencyTimeout
            )
            .AddHttpMessageHandler<DependencyCorrelationHandler>()
            .AddTypedClient<AuthSessionClient>()
            .AddTypedClient<UserProfileClient>()
            .AddTypedClient<ILearningOwners, LearningOwnersClient>();
        return services;
    }
}
