namespace Vairas.LearningTracking.Security.Actors;

public interface ILearningActorFactory
{
    /// <summary>Turns the signed token of a request into the acting user, checked with the services that own the session and the profile.</summary>
    Task<LearningActor> CreateAsync(HttpContext http, CancellationToken ct);
}
