using Microsoft.Extensions.Options;
using Vairas.LearningTracking.Configuration.Options;
using Vairas.LearningTracking.Persistence;

namespace Vairas.LearningTracking.Configuration;

public static class ConfigureDatabase
{
    public static IServiceCollection AddLearningDatabase(this IServiceCollection services)
    {
        // Delivery and reconciliation workers connect with their own, separately granted database role.
        return services.AddPersistence(
            provider => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.LearningTracking,
            provider => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Delivery
        );
    }
}
