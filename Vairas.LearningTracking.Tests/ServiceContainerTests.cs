extern alias LearningApi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Vairas.LearningTracking.Configuration.Options;

namespace Vairas.LearningTracking.Tests;

[TestFixture, Category("Unit")]
public sealed class ServiceContainerTests
{
    // Development hosts validate the container when it is built: every registered service must be constructible
    // and no singleton may hold a scoped service. The test host does not do this by default. No database is
    // needed: the connection string is read only when the first query is made.
    [Test]
    public void The_service_container_passes_build_and_scope_validation()
    {
        using var factory = new WebApplicationFactory<LearningApi::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseContentRoot(Path.Combine(PostgresFixture.Root, "Vairas.LearningTracking"));
            builder.UseSetting("ConnectionStrings:LearningTracking", "Host=localhost;Username=nobody");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureTestServices(services =>
                services.AddSingleton(new ChecklistOptions { SyntheticMode = true, Policies = [] })
            );
            builder.UseDefaultServiceProvider(options =>
            {
                options.ValidateOnBuild = true;
                options.ValidateScopes = true;
            });
        });

        Assert.DoesNotThrow(() => _ = factory.Services);
    }
}
