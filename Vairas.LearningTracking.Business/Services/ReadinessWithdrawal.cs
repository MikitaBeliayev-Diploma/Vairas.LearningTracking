namespace Vairas.LearningTracking.Business.Services;

public sealed class ReadinessWithdrawal(
    IStudentTrainingRepository trainingRepository,
    ISchoolStateRepository schoolStateRepository,
    IReadinessRepository readinessRepository,
    IOutboxRepository outboxRepository,
    IAuditTrail auditTrail,
    TimeProvider clock
) : IReadinessWithdrawal
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task RecordChangeAsync(
        Guid school,
        IEnumerable<Guid> enrollments,
        LearningActor actor,
        string reason,
        CancellationToken ct,
        InvalidationScope scope = InvalidationScope.HistoricalReviewRequired,
        DateTimeOffset? effective = null,
        Guid? preserveDecision = null,
        bool material = true
    )
    {
        foreach (var enrollment in enrollments.Distinct().Order())
        {
            var training = await trainingRepository.FindAsync(enrollment, ct);
            if (training is null)
            {
                continue;
            }

            training.DependencyRevision++;
            foreach (var decision in await readinessRepository.ListStandingApprovalsAsync(enrollment, ct))
            {
                if (decision.Id == preserveDecision)
                {
                    continue;
                }

                if (!material)
                {
                    // AC-067: the journal changed, but no confirmed prerequisite fact did. The approval stands; its evaluation is
                    // carried to the new revision so that it is not reported as stale, and the carry is audited.
                    var evaluation = await readinessRepository
                        .FindEvaluationAsync(decision.EvaluationId, ct)
                        .RequiredAsync();
                    if (evaluation.DependencyRevision == training.DependencyRevision - 1)
                    {
                        evaluation.DependencyRevision = training.DependencyRevision;
                        auditTrail.Record(
                            school,
                            actor,
                            "ReadinessCarriedForward",
                            decision.Id,
                            reason: reason,
                            dependency: training.DependencyRevision
                        );
                    }
                    continue;
                }
                decision.InvalidatedAt = LearningTime.NotBefore(Now, decision.DecidedAt);
                decision.InvalidatedBy = actor.UserId;
                decision.InvalidationReason = reason;
                decision.InvalidationDependencyRevision = training.DependencyRevision;
                decision.InvalidationScope =
                    scope == InvalidationScope.ProspectiveOnly && effective < decision.DecidedAt
                        ? InvalidationScope.HistoricalReviewRequired
                        : scope;
                decision.InvalidationEffectiveAt =
                    scope == InvalidationScope.ProspectiveOnly
                        ? effective ?? LearningTime.NotBefore(Now, decision.DecidedAt)
                        : effective;
                auditTrail.Record(
                    school,
                    actor,
                    "ReadinessInvalidated",
                    decision.Id,
                    reason: reason,
                    dependency: training.DependencyRevision
                );
            }
            outboxRepository.Add(
                LearningEvents.Create(
                    school,
                    enrollment,
                    training.DependencyRevision,
                    LearningEventTypes.TrainingEvidenceInvalidated,
                    new TrainingEvidenceInvalidatedEvent(school, enrollment, training.DependencyRevision, reason),
                    actor,
                    Now
                )
            );
        }
    }

    /// <summary>
    /// A command observes School authority only for the enrollment it concerns. A newer School revision by itself says
    /// nothing about other learners: an approval is withdrawn only when its own enrollment changed (AC-067, AC-081).
    /// The school-wide revision is advanced by <see cref="RevalidateSchoolAuthority"/>, which re-checks each enrollment
    /// that still holds an approval; a command never advances it, so that re-check is not skipped.
    /// </summary>
    public async Task ObserveAuthorityAsync(
        Guid school,
        LearningAuthority authority,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var state = await schoolStateRepository.FindSchoolStateAsync(school, ct);
        if (state is not null && authority.SchoolRevision < state.Revision)
        {
            throw new ServiceUnavailableException(FailureReasons.SchoolRevisionStale);
        }

        if (authority.EnrollmentId is Guid enrollment && authority.EnrollmentRevision > 0)
        {
            await ObserveEnrollment(school, enrollment, authority, actor, ct);
        }
    }

    /// <summary>Records the enrollment's School revision and status; returns after withdrawing its approvals when either changed.</summary>
    private async Task<bool> ObserveEnrollment(
        Guid school,
        Guid enrollment,
        LearningAuthority authority,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var source = await schoolStateRepository.FindEnrollmentStateAsync(enrollment, ct);
        if (source is null || authority.EnrollmentRevision < source.Revision)
        {
            return false;
        }

        var changed =
            source.Revision > 0
            && (source.Revision != authority.EnrollmentRevision || source.Status != authority.EnrollmentStatus);
        source.Revision = authority.EnrollmentRevision;
        source.Status = authority.EnrollmentStatus;
        source.VerifiedAt = Now;
        if (changed)
        {
            await RecordChangeAsync(
                school,
                [enrollment],
                actor,
                "ENROLLMENT_SOURCE_CHANGED",
                ct,
                InvalidationScope.ProspectiveOnly
            );
        }

        return changed;
    }
}
