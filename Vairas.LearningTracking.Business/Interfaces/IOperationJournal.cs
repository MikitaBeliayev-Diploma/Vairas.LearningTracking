namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Runs a command once per Idempotency-Key: a repeated request gets the stored answer, the same key with another request is refused.</summary>
public interface IOperationJournal
{
    Task<CommandOutcome<TResult>> ExecuteAsync<TRequest, TResult>(
        Guid school,
        Guid operation,
        string command,
        Guid? target,
        TRequest payload,
        LearningActor actor,
        LearningAuthority authority,
        Func<Task<TResult>> apply,
        CancellationToken ct
    );
}
