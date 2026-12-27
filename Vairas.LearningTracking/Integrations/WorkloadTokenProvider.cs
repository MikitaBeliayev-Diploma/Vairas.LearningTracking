namespace Vairas.LearningTracking.Integrations;

/// <summary>
/// One token is kept and used by every request until it is about to expire. It is the one class that takes its HTTP
/// client from the factory: it lives as long as the service does and must not hold a client for that long.
/// </summary>
public sealed class WorkloadTokenProvider(
    IHttpClientFactory factory,
    IOptions<DependencyOptions> options,
    TimeProvider clock
) : IWorkloadTokenProvider, IDisposable
{
    /// <summary>A token is not used in its last seconds, and one that lives no longer than that is refused.</summary>
    private const int ExpiryMarginSeconds = 30;

    /// <summary>However long a token lives, the service asks for a new one at least once an hour.</summary>
    private const int LongestCacheSeconds = 3600;

    private readonly SemaphoreSlim gate = new(1, 1);
    private string? token;
    private DateTimeOffset expiresAt;

    public async Task<string> GetAsync(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (token is not null && expiresAt > clock.GetUtcNow().AddSeconds(ExpiryMarginSeconds))
            {
                return token;
            }

            var issued = await RequestAsync(ct);
            token = issued.AccessToken;
            expiresAt = clock.GetUtcNow().AddSeconds(Math.Min(issued.ExpiresIn, LongestCacheSeconds));
            return token;
        }
        catch (Exception e)
            when (e is HttpRequestException or JsonException
                || e is OperationCanceledException && !ct.IsCancellationRequested
            )
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable, e);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<WorkloadTokenResponse> RequestAsync(CancellationToken ct)
    {
        var settings = options.Value;
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(new Uri(settings.AuthBaseUrl), IntegrationConstants.TokenPath)
        )
        {
            Content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = settings.ClientId,
                    ["client_secret"] = settings.ClientSecret,
                    ["scope"] = settings.Scope,
                }
            ),
        };
        using var response = await factory
            .CreateClient(IntegrationConstants.DependenciesClientName)
            .SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }

        var issued = await response.Content.ReadFromJsonAsync<WorkloadTokenResponse>(ct);
        if (
            issued is null
            || string.IsNullOrWhiteSpace(issued.AccessToken)
            || issued.TokenType != SecurityConstants.BearerScheme
            || issued.ExpiresIn <= ExpiryMarginSeconds
        )
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }

        return issued;
    }

    public void Dispose()
    {
        gate.Dispose();
    }
}
