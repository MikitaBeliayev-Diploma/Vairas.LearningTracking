namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Rolls back on disposal unless it was committed. What was read inside it is not changed afterwards.</summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    /// <summary>Saves what is still pending and commits.</summary>
    Task CommitAsync(CancellationToken ct);
}
