namespace Vairas.LearningTracking.Integrations;

public interface IWorkloadTokenProvider
{
    /// <summary>The token this service calls the others with as itself.</summary>
    Task<string> GetAsync(CancellationToken ct);
}
