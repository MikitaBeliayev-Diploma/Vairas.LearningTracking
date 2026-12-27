namespace Vairas.LearningTracking.Configuration;

public static class AuthorizationConfiguration
{
    private static readonly string[] WorkloadScopes =
    [
        AuthorizationPolicies.PlanningRead,
        AuthorizationPolicies.ReadinessRead,
        AuthorizationPolicies.ProgrammesRead,
        AuthorizationPolicies.EvidenceRead,
        AuthorizationPolicies.NotificationsRead,
        AuthorizationPolicies.DocumentsRead,
        AuthorizationPolicies.DocumentsDecide,
    ];

    public static IServiceCollection AddEntryAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.LearningEntry, policy =>
                policy.AddRequirements(new LearningEntryRequirement())
            );
            foreach (var scope in WorkloadScopes)
            {
                options.AddPolicy(scope, policy => policy.AddRequirements(new LearningEntryRequirement(scope)));
            }
        });
        services.AddScoped<IAuthorizationHandler, LearningEntryAuthorizationHandler>();
        return services;
    }
}
