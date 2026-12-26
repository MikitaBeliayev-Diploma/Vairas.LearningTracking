namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The progress of a learner and the readiness for a final assessment: evaluation and decision.</summary>
public interface IReadinessService
{
    Task<ProgressDto> ProgressAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);

    Task<CommandOutcome<ReadinessDto>> EvaluateAsync(
        Guid school,
        Guid enrollment,
        EvaluateReadinessCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ReadinessDto[]> ReadinessAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);
}
