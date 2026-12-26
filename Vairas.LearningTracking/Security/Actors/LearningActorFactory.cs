namespace Vairas.LearningTracking.Security.Actors;

public sealed class LearningActorFactory(AuthSessionClient sessions, UserProfileClient profiles, TimeProvider clock)
    : ILearningActorFactory
{
    /// <summary>
    /// The order of the checks decides which error the caller sees: the token, then the session, then the bearer
    /// header, then the profile.
    /// </summary>
    public async Task<LearningActor> CreateAsync(HttpContext http, CancellationToken ct)
    {
        var authenticated = await http.AuthenticateAsync(SecurityConstants.UserScheme);
        if (
            !authenticated.Succeeded
            || authenticated.Principal is not ClaimsPrincipal user
            || !Guid.TryParse(user.FindFirstValue(SecurityConstants.SubjectClaim), out var identityId)
            || identityId == Guid.Empty
            || !Guid.TryParse(user.FindFirstValue(SecurityConstants.SessionIdClaim), out var sessionId)
            || sessionId == Guid.Empty
        )
        {
            throw new UnauthorizedException(FailureReasons.InvalidIdentity);
        }

        var started = clock.GetUtcNow();
        var session = await sessions.ValidateAsync(identityId, sessionId, ct);
        if (
            session.IdentityId != identityId
            || session.SessionId != sessionId
            || session.ValidUntil <= clock.GetUtcNow()
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidSessionEvidence);
        }

        if (!session.Active)
        {
            throw new UnauthorizedException(FailureReasons.SessionInvalid);
        }

        var authorizationHeader = http.Request.Headers.Authorization.ToString();
        if (!authorizationHeader.StartsWith(SecurityConstants.BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedException(FailureReasons.AuthenticationRequired);
        }

        var profile = ReadPreviewDelegation.Marked(user)
            ? await profiles.GetAssistantActorAsync(identityId, sessionId, ct)
            : await profiles.GetSelfAsync(authorizationHeader[SecurityConstants.BearerPrefix.Length..], ct);
        if (profile.UserId == Guid.Empty || profile.Status != IntegrationConstants.ActiveUserStatus)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        // The actor is trusted for a short time from the start of the check, and never longer than the session.
        var trustedUntil = started.AddSeconds(IntegrationConstants.ActorTrustSeconds);
        return new(
            identityId,
            profile.UserId,
            profile.StudentId,
            profile.TeacherId,
            session.ValidUntil < trustedUntil ? session.ValidUntil : trustedUntil,
            CorrelationMiddleware.GetId(http)
        );
    }
}
