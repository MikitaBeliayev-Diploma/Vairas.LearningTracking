namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The decision of the assessor on an evaluated readiness, and the history of such decisions.</summary>
public interface IReadinessDecisionService
{
    Task<CommandResult<ReadinessResponse>> DecideAsync(
        Guid school,
        Guid enrollment,
        ReadinessDecisionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    /// <summary>R.25 / AC-064: the whole decision history of the enrollment's readiness, newest first, for whoever may read
    /// its readiness.</summary>
    Task<ReadinessDecisionHistoryItem[]> ReadinessDecisionsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );
}
