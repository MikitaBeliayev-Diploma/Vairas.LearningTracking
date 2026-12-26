namespace Vairas.LearningTracking.Business.Services;

public sealed class LessonSourceService(
    IUnitOfWork unitOfWork,
    ILessonSourceRepository sourceRepository,
    IPracticalRecordRepository practicalRepository,
    ITheoryRecordRepository theoryRepository,
    IReadinessRepository readinessRepository,
    ILearningOwners owners,
    ILearningAdmission admission,
    IReadinessWithdrawal readinessWithdrawal,
    IAuditTrail auditTrail,
    ITrainingCreditCalculator creditCalculator,
    IInboxJournal inboxJournal,
    TimeProvider clock
) : ILessonSourceService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private async Task<Guid[]> SourceEnrollments(LessonSourceSnapshot source, CancellationToken ct)
    {
        if (source.EnrollmentId is Guid enrollment)
        {
            return [enrollment];
        }

        var records = await theoryRepository.ListByLessonAsync(source.LessonId, ct);
        var ids = records.Select(x => x.Id).ToArray();
        var versions = await theoryRepository.ListVersionsOfRecordsAsync(ids, ct);
        var versionIds = versions.Select(x => x.Id).ToArray();
        return (await theoryRepository.ListAttendanceOfVersionsAsync(versionIds, ct))
            .Select(x => x.EnrollmentId)
            .Distinct()
            .ToArray();
    }

    public async Task<LessonSourceSnapshot> ReconcileAsync(
        Guid school,
        Guid lesson,
        TrainingSource incoming,
        LearningActor actor,
        CancellationToken ct,
        Guid? eventId = null,
        IntegrationMessage? message = null
    )
    {
        if (incoming.SchoolId != school || incoming.LessonId != lesson || incoming.LessonRevision < 1)
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidSourceIdentity);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        var state = await sourceRepository.FindStateAsync(lesson, ct);
        var previous = state is null
            ? null
            : await sourceRepository.FindSnapshotAsync(state.CurrentSnapshotId, ct).RequiredAsync();
        if (message is not null && await inboxJournal.ReceivedAsync(message, ct))
        {
            return previous ?? throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }
        // A stale revision cannot poison a newer source even when its old body is malformed.
        if (previous is not null && incoming.LessonRevision < previous.LessonRevision)
        {
            if (message is not null)
            {
                inboxJournal.Accept(message);
                await transaction.CommitAsync(ct);
            }
            return previous;
        }
        var source = incoming.ToSnapshot(Now, eventId);
        if (
            !LearningRules.SourceShape(source)
            || previous is not null
                && incoming.LessonRevision == previous.LessonRevision
                && !LearningRules.SameSource(source, previous)
        )
        {
            if (state is not null)
            {
                state.Freshness = Freshness.ReconciliationPending;
                state.Reason = "SOURCE_REVISION_CONFLICT";
                await readinessWithdrawal.RecordChangeAsync(
                    school,
                    await SourceEnrollments(previous!, ct),
                    actor,
                    state.Reason,
                    ct
                );
                auditTrail.Record(school, actor, "SourceHeld", lesson, source: previous!.Id, reason: state.Reason);
                await transaction.CommitAsync(ct);
            }
            throw new ServiceUnavailableException(FailureReasons.SourceReconciliationRequired);
        }
        if (previous is not null && incoming.LessonRevision == previous.LessonRevision)
        {
            state!.Freshness = Freshness.Current;
            state.LastVerifiedAt = Now;
            state.Reason = null;
            if (message is not null)
            {
                inboxJournal.Accept(message);
            }

            await transaction.CommitAsync(ct);
            return previous;
        }
        sourceRepository.Add(source);
        if (state is null)
        {
            state = new LessonSourceState
            {
                Id = Guid.NewGuid(),
                SchoolId = school,
                LessonId = lesson,
            };
            sourceRepository.Add(state);
        }
        state.CurrentSnapshotId = source.Id;
        state.Freshness = Freshness.Current;
        state.LastVerifiedAt = Now;
        state.Reason = null;
        var affected = await SourceEnrollments(source, ct);
        if (previous is not null)
        {
            affected = affected.Concat(await SourceEnrollments(previous, ct)).Distinct().ToArray();
        }
        // A lesson seen for the first time carries no record yet, so it changes no confirmed fact (AC-067).
        await readinessWithdrawal.RecordChangeAsync(
            school,
            affected,
            actor,
            "SCHEDULING_SOURCE_CHANGED",
            ct,
            material: previous is not null
        );
        auditTrail.Record(school, actor, "SourceReconciled", lesson, source: source.Id);
        if (message is not null)
        {
            inboxJournal.Accept(message);
        }

        await transaction.CommitAsync(ct);
        return source;
    }

    private async Task MarkUnavailable(Guid school, Guid lesson, LearningActor actor, CancellationToken ct)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        var state = await sourceRepository.FindStateAsync(lesson, ct);
        if (state is null || state.Freshness == Freshness.Unavailable)
        {
            return;
        }

        state.Freshness = Freshness.Unavailable;
        state.Reason = "SOURCE_UNAVAILABLE";
        var previous = await sourceRepository.FindSnapshotAsync(state.CurrentSnapshotId, ct).RequiredAsync();
        await readinessWithdrawal.RecordChangeAsync(
            school,
            await SourceEnrollments(previous, ct),
            actor,
            state.Reason,
            ct
        );
        auditTrail.Record(school, actor, "SourceUnavailable", lesson, source: previous.Id);
        await transaction.CommitAsync(ct);
    }

    private async Task<bool> KnownSource(Guid school, Guid lesson, CancellationToken ct)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return await sourceRepository.FindStateAsync(lesson, ct) is not null;
    }

    public async Task<LessonSourceSnapshot> FetchAsync(
        Guid school,
        Guid lesson,
        LearningActor actor,
        CancellationToken ct
    )
    {
        TrainingSource incoming;
        try
        {
            incoming = await owners.SourceAsync(school, lesson, ct);
        }
        catch (VairasBaseException e) when (e is ServiceUnavailableException or NotFoundException)
        {
            // A lesson Learning Tracking has never seen and Scheduling does not show is foreign or absent: not found, the
            // same answer as for any other identifier the caller may not see. A known source that disappears is stale.
            if (e is NotFoundException && !await KnownSource(school, lesson, ct))
            {
                throw new NotFoundException(FailureReasons.NotFound);
            }

            await MarkUnavailable(school, lesson, actor, ct);
            throw new ServiceUnavailableException(FailureReasons.SourceUnavailable);
        }
        return await ReconcileAsync(school, lesson, incoming, actor, ct);
    }

    public async Task<LessonSourceSnapshotResult> VerifySourceAsync(
        Guid school,
        Guid lesson,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(lesson);
        admission.Admit(actor);
        var incoming = await owners.SourceAsync(school, lesson, ct);
        // The source read from Scheduling names the instructor; that is the connection of this teacher to the learner.
        var authority = await admission.AuthorizeAsync(
            school,
            actor,
            incoming.EnrollmentId,
            ct,
            incoming.TeacherId,
            incoming.GroupId,
            incoming.EnrollmentId is not null && actor.TeacherId == incoming.TeacherId
        );
        if (
            !authority.Administrator
            && !(authority.Teacher && actor.TeacherId == incoming.TeacherId)
            && !authority.Self
        )
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var source = await ReconcileAsync(school, lesson, incoming, actor, ct);
        return new(
            source.Id,
            source.LessonId,
            source.LessonRevision,
            Freshness.Current,
            source.PhysicallyCompleted,
            source.ActualStart,
            source.ActualEnd
        );
    }

    public async Task<LessonSourceSnapshot> RequireCurrentAsync(Guid id, Guid lesson, CancellationToken ct)
    {
        var source = await sourceRepository.FindSnapshotAsync(id, ct).RequiredAsync();
        var state = await sourceRepository.FindStateAsync(lesson, ct)
            ?? throw new UnprocessableEntityException(FailureReasons.VerifiedSourceRequired);
        if (source.LessonId != lesson || state.CurrentSnapshotId != id || state.Freshness != Freshness.Current)
        {
            throw new ConflictException(FailureReasons.SourceStale);
        }

        return source;
    }

    public async Task<bool> RefreshAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct)
    {
        Guid[] lessons;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            var practical = await practicalRepository.ListByEnrollmentAsync(enrollment, ct);
            var attendance = await theoryRepository.ListAttendanceOfEnrollmentAsync(enrollment, ct);
            var ids = attendance.Select(x => x.RecordVersionId).ToArray();
            var theory = await theoryRepository.ListVersionsByIdsAsync(ids, ct);
            lessons = practical
                .Select(x => x.LessonId)
                .Concat(theory.Select(x => x.LessonId))
                .Distinct()
                .Order()
                .ToArray();
        }
        var verified = true;
        foreach (var lesson in lessons)
        {
            try
            {
                await FetchAsync(school, lesson, actor, ct);
            }
            catch (ServiceUnavailableException)
            {
                verified = false;
            }
        }
        await RevalidateApproversAsync(school, enrollment, actor, ct);
        return verified;
    }

    public async Task RevalidateApproversAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct)
    {
        ReadinessDecision[] active;
        bool policyVerified;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            active = (await readinessRepository.ListStandingApprovalsAsync(enrollment, ct)).ToArray();
            if (active.Length == 0)
            {
                return;
            }

            var c = await creditCalculator.CalculateAsync(enrollment, ct);
            policyVerified = c.SourcesVerified;
        }
        var authorized = policyVerified;
        foreach (var approver in active.Select(x => x.ActorId).Distinct())
        {
            try
            {
                var a = await owners.ApproverAuthorityAsync(school, approver, enrollment, ct);
                if (
                    a.SchoolId != school
                    || a.ActorUserId != approver
                    || a.EnrollmentId != enrollment
                    || !a.Allowed
                    || !a.Assessor
                    || !a.Teacher
                    || a.ValidUntil <= Now
                )
                {
                    authorized = false;
                }
            }
            catch (VairasBaseException e)
                when (e is ForbiddenException or NotFoundException or ServiceUnavailableException)
            {
                authorized = false;
            }
        }
        if (authorized)
        {
            return;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        if ((await readinessRepository.ListStandingApprovalsAsync(enrollment, ct)).Count > 0)
        {
            await readinessWithdrawal.RecordChangeAsync(
                school,
                [enrollment],
                actor,
                "APPROVAL_AUTHORITY_OR_POLICY_UNVERIFIED",
                ct
            );
            await transaction.CommitAsync(ct);
        }
    }
}
