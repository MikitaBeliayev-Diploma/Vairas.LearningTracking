namespace Vairas.LearningTracking.Security.Authorization;

/// <summary>
/// Lets a request in by its route. A public route needs a signed-in user. An internal route needs a workload whose
/// token carries the required scope and which the configuration of this service allows that scope: the token alone
/// is not enough.
/// </summary>
public sealed class LearningEntryAuthorizationHandler(IOptions<JwtOptions> settings)
    : AuthorizationHandler<LearningEntryRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        LearningEntryRequirement requirement
    )
    {
        if (context.Resource is not HttpContext http)
        {
            return;
        }

        if (!http.IsInternalRoute())
        {
            if ((await http.AuthenticateAsync(SecurityConstants.UserScheme)).Succeeded)
            {
                context.Succeed(requirement);
            }

            return;
        }

        var workload = await http.AuthenticateAsync(SecurityConstants.WorkloadScheme);
        if (!workload.Succeeded || workload.Principal is null)
        {
            return;
        }

        var client = workload.Principal.FindFirstValue(SecurityConstants.SubjectClaim);
        var required = requirement.Scope ?? AuthorizationPolicies.EvidenceRead;
        var scopes = workload
            .Principal.FindAll(SecurityConstants.ScopeClaim)
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (
            client is not null
            && settings.Value.WorkloadClients.TryGetValue(client, out var allowed)
            && allowed.Contains(required, StringComparer.Ordinal)
            && scopes.Contains(required, StringComparer.Ordinal)
        )
        {
            context.Succeed(requirement);
        }
    }
}
