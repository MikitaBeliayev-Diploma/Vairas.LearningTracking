using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Business;

/// <summary>One recorded readiness decision (AC-064/065), current or superseded: who decided what, when, why, on which
/// evaluation of which assessment definition, and whether and why it was later invalidated.</summary>
public sealed record ReadinessDecisionHistoryItem(
    Guid DecisionId,
    Guid ReadinessId,
    Guid DefinitionVersionId,
    Guid ProgramVersionId,
    Guid EvaluationId,
    Decision Decision,
    string Reason,
    Guid ActorId,
    DateTimeOffset DecidedAt,
    string AuthorityBasis,
    bool Current,
    DateTimeOffset? InvalidatedAt,
    string? InvalidationReason
);
