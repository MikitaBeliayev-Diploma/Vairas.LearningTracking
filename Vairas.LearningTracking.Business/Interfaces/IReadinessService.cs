namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The progress of a learner and the readiness for a final assessment: evaluation and decision.</summary>
public interface IReadinessService
{
    Task<ProgressResponse> ProgressAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);

    Task<CommandResult<ReadinessResponse>> EvaluateAsync(
        Guid school,
        Guid enrollment,
        EvaluateReadinessRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ReadinessResponse[]> ReadinessAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);
}
