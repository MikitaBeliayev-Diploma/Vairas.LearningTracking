namespace Vairas.LearningTracking.Integrations;

/// <summary>
/// Resolves the user behind a caller. The identity of a token is not the user: the user is known only to User
/// Management.
/// </summary>
public sealed class UserProfileClient(
    HttpClient http,
    IWorkloadTokenProvider tokens,
    IOptions<DependencyOptions> options
) : DependencyClient(http, tokens)
{
    /// <summary>
    /// The profile of the user who owns the token. The token itself is passed on, because User Management returns
    /// the profile of whoever calls it.
    /// </summary>
    public Task<ActorProfileResponse> GetSelfAsync(string userToken, CancellationToken ct)
    {
        return GetAsync<ActorProfileResponse>(
            options.Value.UserManagementBaseUrl,
            IntegrationConstants.SelfProfilePath,
            ct,
            userToken
        );
    }

    /// <summary>The profile of the user the assistant reads for. A delegated token is not accepted by the self-profile route.</summary>
    public Task<ActorProfileResponse> GetAssistantActorAsync(Guid identityId, Guid sessionId, CancellationToken ct)
    {
        return PostAsync<ActorProfileResponse>(
            options.Value.UserManagementBaseUrl,
            IntegrationConstants.AssistantActorPath,
            new { identityId, sessionId },
            ct
        );
    }

    /// <summary>Refuses a user that User Management does not know as active.</summary>
    public async Task RequireActiveAsync(Guid userId, CancellationToken ct)
    {
        var status = await GetAsync<UserStatusResponse>(
            options.Value.UserManagementBaseUrl,
            Route(IntegrationConstants.UserStatusPathFormat, userId),
            ct
        );
        if (status.UserId != userId || !status.Active)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
    }
}
