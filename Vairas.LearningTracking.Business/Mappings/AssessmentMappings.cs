namespace Vairas.LearningTracking.Business.Mappings;

public static class AssessmentMappings
{
    public static AssessmentDto ToDto(
        Assessment attempt,
        AssessmentResultVersion result,
        ReadinessDecision? decision
    ) =>
        new(
            attempt.Id,
            result.Id,
            attempt.EnrollmentId,
            attempt.DefinitionVersionId,
            attempt.AttemptNumber,
            attempt.Revision,
            result.Version,
            result.Mark,
            result.Outcome,
            LearningRules.HistoricalStatus(result, decision),
            result.AssessedAt,
            result.ReadinessDecisionId,
            decision?.InvalidatedAt,
            result.ReviewedInvalidationAt
        );
}
