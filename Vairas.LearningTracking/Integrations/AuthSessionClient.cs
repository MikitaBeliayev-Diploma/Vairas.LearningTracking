namespace Vairas.LearningTracking.Integrations;

public sealed class AuthSessionClient(
    HttpClient http,
    IWorkloadTokenProvider tokens,
    IOptions<DependencyOptions> options
) : DependencyClient(http, tokens)
{
    /// <summary>Asks Authentication whether the session of a signed token is still open.</summary>
    public Task<SessionValidationResponse> ValidateAsync(Guid identityId, Guid sessionId, CancellationToken ct)
    {
        return PostAsync<SessionValidationResponse>(
            options.Value.AuthBaseUrl,
            IntegrationConstants.SessionValidationPath,
            new { identityId, sessionId },
            ct
        );
    }
}
