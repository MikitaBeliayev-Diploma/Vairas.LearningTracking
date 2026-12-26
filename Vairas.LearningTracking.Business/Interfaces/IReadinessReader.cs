namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The readiness of a learner for an assessment as it is shown: the latest evaluation with its results and decision.</summary>
public interface IReadinessReader
{
    Task<ReadinessResponse> ReadAsync(AssessmentReadiness root, CancellationToken ct);
}
