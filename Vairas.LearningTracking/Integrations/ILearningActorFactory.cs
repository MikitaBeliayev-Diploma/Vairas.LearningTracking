namespace Vairas.LearningTracking.Integrations;

public interface ILearningActorFactory
{
    Task<LearningActor> CreateAsync(HttpContext http, CancellationToken ct);
}
