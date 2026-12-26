namespace Vairas.LearningTracking.Configuration;

public static class RateLimitingConfiguration
{
    /// <summary>How many requests one caller may make within <see cref="Window"/>.</summary>
    private const int RequestsPerWindow = 300;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private const string HealthPartition = "health";

    /// <summary>The partition of a request that names neither a person nor an address.</summary>
    private const string AnonymousPartition = "anonymous";

    public static IServiceCollection AddRequestRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                http.Request.Path.StartsWithSegments(ApiConstants.HealthPathPrefix)
                    ? RateLimitPartition.GetNoLimiter(HealthPartition)
                    : RateLimitPartition.GetFixedWindowLimiter(
                        http.User.FindFirstValue(SecurityConstants.SubjectClaim)
                            ?? http.Connection.RemoteIpAddress?.ToString()
                            ?? AnonymousPartition,
                        _ =>
                            new()
                            {
                                PermitLimit = RequestsPerWindow,
                                Window = Window,
                                QueueLimit = 0,
                            }
                    )
            );
            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = ((int)Window.TotalSeconds).ToString(
                    CultureInfo.InvariantCulture
                );
                await context.HttpContext.WriteProblemAsync(
                    StatusCodes.Status429TooManyRequests,
                    ApiErrorCodes.RateLimitExceeded,
                    ApiConstants.RateLimitExceededTitle,
                    ct
                );
            };
        });
        return services;
    }
}
