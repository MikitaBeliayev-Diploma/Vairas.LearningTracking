namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The practical part of the journal: the record of a driving lesson and the answers of both participants.</summary>
public interface IPracticalJournalService
{
    Task<PracticalRecordResult[]> PracticalRecordsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );

    Task<CommandResult<PracticalRecordResult>> PracticalAsync(
        Guid? id,
        PracticalFactsRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<PracticalRecordResult> PracticalReadAsync(Guid school, Guid id, LearningActor actor, CancellationToken ct);

    Task<CommandResult<PracticalRecordResult>> RespondAsync(
        Guid school,
        Guid id,
        long revision,
        ResponseKind response,
        string? reason,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
