using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.LearningTracking.Business;

/// <summary>Current authenticated actor. Profile identities are resolved through User Management.</summary>
public sealed record LearningActor(
    Guid IdentityId,
    Guid UserId,
    Guid? StudentId,
    Guid? TeacherId,
    DateTimeOffset ValidUntil,
    string CorrelationId,
    Channel Channel = Channel.Web
)
{
    /// <summary>The service itself, acting on an event of another service or on a scheduled check.</summary>
    public static LearningActor System(string correlationId)
    {
        return new(
            Guid.Empty,
            Guid.Parse("c0631ba1-81c9-4ce0-9e04-840def1f0a13"),
            null,
            null,
            DateTimeOffset.MaxValue,
            correlationId,
            Channel.Integration
        );
    }
}
