var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddChecklistPolicyFile();
builder.Logging.AddJsonLogging();

// The connection strings are read when they are first needed, so a host built for a test can still replace the
// configuration. DatabaseOptionsValidator stops the service at startup when one is missing. The delivery and
// reconciliation workers connect with their own, separately granted database role.
builder
    .Services.AddBusiness()
    .AddPersistence(
        provider => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.LearningTracking,
        provider => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Delivery
    )
    .AddApi(builder.Configuration);

var app = builder.Build();

// Fail fast: the external checklist policies are bound and verified before the first request.
_ = app.Services.GetRequiredService<IChecklistRegistry>();

app.UseMiddleware<CorrelationMiddleware>();
app.UseExceptionHandler();
app.UseProblemStatusCodePages();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseAuthentication();
app.UseMiddleware<ReadPreviewDelegationMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapServiceHealthChecks();
app.MapOpenApiDocument();

app.Run();

public partial class Program;
