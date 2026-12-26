namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The answers of the teacher and the learner to a practical record: confirmation and dispute.</summary>
public interface IPracticalConfirmationService
{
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
