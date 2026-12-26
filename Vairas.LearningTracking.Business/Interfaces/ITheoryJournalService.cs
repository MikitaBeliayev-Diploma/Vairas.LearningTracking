namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The theory part of the journal: the record of a group lesson with the attendance of each learner.</summary>
public interface ITheoryJournalService
{
    Task<CommandResult<TheoryRecordResult>> TheoryAsync(
        Guid? id,
        TheoryFactsRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<Roster> TheoryRosterAsync(Guid school, Guid lesson, LearningActor actor, CancellationToken ct);

    Task<TheoryRecordResult[]> TheoryRecordsAsync(Guid school, Guid lesson, LearningActor actor, CancellationToken ct);

    Task<TheoryRecordResult> TheoryReadAsync(Guid school, Guid id, LearningActor actor, CancellationToken ct);

    Task<CommandResult<TheoryRecordResult>> ConfirmTheoryAsync(
        Guid school,
        Guid id,
        long revision,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
