namespace Vairas.LearningTracking.Middleware;

/// <summary>
/// Gives every request one correlation ID: the one the caller sent, if it is well formed, or a new one. The ID is
/// returned in the response header, written into every problem body and attached to every log line of the request.
/// </summary>
public sealed class CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
{
    /// <summary>Under this name the ID is kept for the request and written to the log scope.</summary>
    public const string ItemKey = "CorrelationId";

    private const int LongestId = 128;

    public static string GetId(HttpContext http)
    {
        return (string?)http.Items[ItemKey] ?? http.TraceIdentifier;
    }

    public async Task InvokeAsync(HttpContext http)
    {
        var supplied = http.Request.Headers[ApiConstants.CorrelationIdHeader].ToString();
        var id =
            supplied.Length is > 0 and <= LongestId
            && supplied.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
                ? supplied
                : Guid.NewGuid().ToString("D");
        http.Items[ItemKey] = id;
        http.Response.Headers[ApiConstants.CorrelationIdHeader] = id;
        http.Response.Headers.CacheControl = "no-store";
        using (logger.BeginScope(new Dictionary<string, object> { [ItemKey] = id }))
        {
            await next(http);
        }
    }
}
