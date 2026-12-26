namespace Vairas.LearningTracking.Integrations;

public interface IWorkloadTokens
{
    Task<string> GetAsync(CancellationToken ct);
}
