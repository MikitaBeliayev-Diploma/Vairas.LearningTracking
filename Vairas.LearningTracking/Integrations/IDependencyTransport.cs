namespace Vairas.LearningTracking.Integrations;

public interface IDependencyTransport
{
    Task<T> SendAsync<T>(string origin, string route, object? body, string? userToken, CancellationToken ct);
}
