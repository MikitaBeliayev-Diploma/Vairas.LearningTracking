namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Advances the dependency revision of an enrollment when something it relied on changes, and withdraws or carries the approvals that stood on it.</summary>
public interface IReadinessWithdrawal
{
    Task RecordChangeAsync(
        Guid school,
        IEnumerable<Guid> enrollments,
        LearningActor actor,
        string reason,
        CancellationToken ct,
        InvalidationScope scope = InvalidationScope.HistoricalReviewRequired,
        DateTimeOffset? effective = null,
        Guid? preserveDecision = null,
        bool material = true
    );

    /// <summary>
    /// A command observes School authority only for the enrollment it concerns. A newer School revision by itself says
    /// nothing about other learners: an approval is withdrawn only when its own enrollment changed (AC-067, AC-081).
    /// The school-wide revision is advanced by <see cref="RevalidateSchoolAuthority"/>, which re-checks each enrollment
    /// that still holds an approval; a command never advances it, so that re-check is not skipped.
    /// </summary>
    Task ObserveAuthorityAsync(Guid school, LearningAuthority authority, LearningActor actor, CancellationToken ct);
}
