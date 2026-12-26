namespace Vairas.LearningTracking.Utils;

public static class HttpContextExtensions
{
    /// <summary>
    /// Writes a problem response in the one format the service uses. Needed outside the exception handler too:
    /// authentication challenges, the rate limit and bare status codes never pass through an exception.
    /// </summary>
    public static async Task WriteProblemAsync(
        this HttpContext http,
        int status,
        string code,
        string title,
        CancellationToken ct = default
    )
    {
        http.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Instance = http.Request.Path,
        };
        problem.Extensions[ApiConstants.ProblemCodeField] = code;
        problem.Extensions[ApiConstants.ProblemCorrelationIdField] = CorrelationMiddleware.GetId(http);
        await http.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: ApiConstants.ProblemContentType,
            cancellationToken: ct
        );
    }

    /// <summary>Whether the request came to a route other services call.</summary>
    public static bool IsInternalRoute(this HttpContext http)
    {
        return http.Request.Path.StartsWithSegments(ApiConstants.InternalPathPrefix);
    }
}
