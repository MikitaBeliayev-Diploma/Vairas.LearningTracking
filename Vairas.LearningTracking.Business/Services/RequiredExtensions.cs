namespace Vairas.LearningTracking.Business.Services;

public static class RequiredExtensions
{
    /// <summary>A row the command cannot go on without. A missing one is answered as not found.</summary>
    public static async Task<T> RequiredAsync<T>(this Task<T?> row)
        where T : class
    {
        return await row ?? throw new NotFoundException(FailureReasons.NotFound);
    }
}
