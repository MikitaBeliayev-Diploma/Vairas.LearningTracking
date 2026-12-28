namespace Vairas.LearningTracking.Business.Tests.Services;

[TestFixture, Category("Unit")]
public sealed class BusinessTests
{
    [Test]
    public async Task Publication_binding_and_draft_history_are_explicit()
    {
        var w = new TestWorld();
        await w.Published();
        var programs = await w.Programs.ProgramsAsync(w.School, w.Admin, default);
        Assert.That(programs.Single().ProgramId, Is.EqualTo(w.Program));
        var versions = await w.Programs.ProgramVersionsAsync(w.School, w.Program, w.Admin, default);
        Assert.That(versions.Select(x => x.ProgramVersionId), Does.Contain(w.ProgramVersion));
        var v = await w.Programs.VersionAsync(w.School, w.ProgramVersion, w.Admin, default);
        Assert.That(v.Status, Is.EqualTo(ProgramStatus.Published));
        Assert.That(v.Curriculum.Assessments, Has.Length.EqualTo(2));
        var replay = (
            await w.Enrollments.StartAsync(
                new(w.School, w.Enrollment, w.ProgramVersion),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        Assert.That(replay.EnrollmentId, Is.EqualTo(w.Enrollment));
        Expect.ThrowsBusinessAsync(async () =>
            await w.ProgramVersions.SaveVersionAsync(
                w.Program,
                w.ProgramVersion,
                v.Curriculum,
                Guid.NewGuid(),
                w.Admin,
                default
            )
        );
        var retired = await w.ProgramVersions.LifecycleAsync(
            w.School,
            w.ProgramVersion,
            "retire",
            new(v.Revision, "Replaced for future enrollments"),
            Guid.NewGuid(),
            w.Admin,
            default
        );
        Assert.That(retired.Value.Status, Is.EqualTo(ProgramStatus.Retired));
        var progress = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(progress.SourcesVerified, Is.True, "Retirement alone preserves pinned historical applicability.");
    }

    [Test]
    public async Task Draft_replacement_preserves_stable_assessment_identity_and_requires_revision()
    {
        var w = new TestWorld();
        var p = (
            await w.Programs.CreateProgramAsync(new(w.School, "B", "Draft"), Guid.NewGuid(), w.Admin, default)
        ).Value;
        var input = w.Curriculum();
        var first = (
            await w.ProgramVersions.SaveVersionAsync(p.ProgramId, null, input, Guid.NewGuid(), w.Admin, default)
        ).Value;
        var edited = await w.ProgramVersions.SaveVersionAsync(
            p.ProgramId,
            first.ProgramVersionId,
            input with
            {
                ExpectedRevision = first.Revision,
                RequiredPracticalMinutes = 120,
            },
            Guid.NewGuid(),
            w.Admin,
            default
        );
        Assert.That(edited.Value.Curriculum.RequiredPracticalMinutes, Is.EqualTo(120));
        Expect.ThrowsBusinessAsync(async () =>
            await w.ProgramVersions.SaveVersionAsync(
                p.ProgramId,
                first.ProgramVersionId,
                input,
                Guid.NewGuid(),
                w.Admin,
                default
            )
        );
    }

    [Test]
    public async Task Idempotency_is_bound_to_actor_command_and_payload()
    {
        var w = new TestWorld();
        var key = Guid.NewGuid();
        var request = new CreateProgramCommand(w.School, "B", "Programme");
        var first = await w.Programs.CreateProgramAsync(request, key, w.Admin, default);
        var retry = await w.Programs.CreateProgramAsync(request, key, w.Admin, default);
        Assert.That(retry.Replayed, Is.True);
        Assert.That(retry.Value, Is.EqualTo(first.Value));
        var error = Expect.ThrowsBusinessAsync(async () =>
            await w.Programs.CreateProgramAsync(request with { Name = "Changed" }, key, w.Admin, default)
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("IDEMPOTENCY_KEY_REUSED"));
        Assert.That(w.Memory.Rows.OfType<TrainingProgram>().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Unknown_school_and_expired_admission_never_apply_commands()
    {
        var w = new TestWorld();
        Expect.ThrowsBusinessAsync(async () =>
            await w.Programs.CreateProgramAsync(new(Guid.NewGuid(), "B", "Denied"), Guid.NewGuid(), w.Admin, default)
        );
        Expect.ThrowsBusinessAsync(async () =>
            await w.Programs.CreateProgramAsync(
                new(w.School, "B", "Denied"),
                Guid.NewGuid(),
                w.Admin with
                {
                    ValidUntil = w.Clock.Now,
                },
                default
            )
        );
        Expect.ThrowsBusinessAsync(async () =>
            await w.Programs.CreateProgramAsync(new(w.School, "B", "Denied"), Guid.NewGuid(), w.Learner, default)
        );
        Assert.That(w.Memory.Rows, Is.Empty);
    }

    [Test]
    public async Task Practical_requires_same_version_dual_confirmation_and_counts_once()
    {
        var w = new TestWorld();
        await w.Published();
        var record = await w.Practical();
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.Zero
        );
        var first = (
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.Zero
        );
        var key = Guid.NewGuid();
        var confirmed = await w.PracticalConfirmations.RespondAsync(
            w.School,
            record.RecordId,
            first.Revision,
            ResponseKind.Confirm,
            null,
            key,
            w.Learner,
            default
        );
        var retry = await w.PracticalConfirmations.RespondAsync(
            w.School,
            record.RecordId,
            first.Revision,
            ResponseKind.Confirm,
            null,
            key,
            w.Learner,
            default
        );
        Assert.That(retry.Replayed, Is.True);
        Assert.That(confirmed.Value.Status, Is.EqualTo("Confirmed"));
        var progress = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(progress.PracticalMinutes, Is.EqualTo(60));
        Assert.That(progress.Percent, Is.EqualTo(50));
        Assert.That(
            (await w.PracticalJournal.PracticalReadAsync(w.School, record.RecordId, w.Admin, default)).Responses,
            Has.Length.EqualTo(2)
        );
        Assert.That(
            (await w.Evidence.ConfirmedAsync(w.School, w.Enrollment, default)).Records.Single().ActualMinutes,
            Is.EqualTo(60)
        );
    }

    [Test]
    public async Task A_record_only_the_learner_confirmed_counts_nothing_and_awaits_the_instructor()
    {
        // AC-076.
        var w = new TestWorld();
        await w.Published();
        var record = await w.Practical();
        var answered = await Confirm(w, record, w.Learner);
        Assert.That(answered.Status, Is.EqualTo("Pending"));
        Assert.That(answered.Responses.Select(x => x.Role), Is.EqualTo(new[] { ResponseRole.Student }));
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.Zero
        );
        Assert.That((await w.Evidence.ConfirmedAsync(w.School, w.Enrollment, default)).Records, Is.Empty);

        await Confirm(w, answered, w.Instructor);
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.EqualTo(60)
        );
    }

    [Test]
    public async Task A_correction_of_a_confirmed_record_removes_its_hours_until_both_confirm_the_new_version()
    {
        // AC-078.
        var w = new TestWorld();
        await w.Published();
        var confirmed = await w.Practical(true);
        async Task<int> Minutes() =>
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes;
        Assert.That(await Minutes(), Is.EqualTo(60));

        var corrected = (
            await w.PracticalJournal.PracticalAsync(
                confirmed.RecordId,
                confirmed.Facts with
                {
                    ExpectedRevision = confirmed.Revision,
                    CorrectionReason = "Correct distance",
                    DistanceKm = 13,
                },
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That((corrected.FactVersion, corrected.Status), Is.EqualTo((2, "Pending")));
        Assert.That(corrected.Responses, Is.Empty);
        Assert.That(await Minutes(), Is.Zero);
        var answered = await Confirm(w, corrected, w.Instructor);
        Assert.That(await Minutes(), Is.Zero, "the learner confirmed only the version before the correction");
        await Confirm(w, answered, w.Learner);
        Assert.That(await Minutes(), Is.EqualTo(60));

        var versions = w.Memory.Rows.OfType<PracticalRecordVersion>().OrderBy(x => x.Version).ToArray();
        Assert.That(
            versions.Select(x => (x.Version, x.DistanceKm, x.CorrectionReason)),
            Is.EqualTo(new (int, decimal?, string?)[] { (1, 12, null), (2, 13, "Correct distance") })
        );
        Assert.That(
            versions.Select(v => w.Memory.Rows.OfType<PracticalRecordResponse>().Count(x => x.RecordVersionId == v.Id)),
            Is.EqualTo(new[] { 2, 2 }),
            "the confirmations of both versions are kept"
        );
    }

    private static async Task<PracticalRecordDto> Confirm(TestWorld w, PracticalRecordDto record, LearningActor actor)
    {
        return (
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                actor,
                default
            )
        ).Value;
    }

    [Test]
    public async Task Administrator_cannot_sign_and_dispute_permanently_closes_version()
    {
        var w = new TestWorld();
        await w.Published();
        var record = await w.Practical();
        Expect.ThrowsBusinessAsync(async () =>
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Admin,
                default
            )
        );
        var disputed = (
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                record.Revision,
                ResponseKind.Dispute,
                "Distance is incorrect",
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        Assert.That(disputed.Status, Is.EqualTo("Disputed"));
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.Zero
        );
        Expect.ThrowsBusinessAsync(async () =>
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                disputed.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        var fixedRecord = (
            await w.PracticalJournal.PracticalAsync(
                record.RecordId,
                record.Facts with
                {
                    ExpectedRevision = disputed.Revision,
                    CorrectionReason = "Correct distance",
                    DistanceKm = 13,
                },
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(fixedRecord.FactVersion, Is.EqualTo(2));
        Assert.That(fixedRecord.Responses, Is.Empty);
    }

    [Test]
    public async Task A_record_for_a_lesson_Scheduling_does_not_show_is_not_found_not_an_outage()
    {
        // R.29: an unknown or foreign lesson is answered like any identifier the caller may not see (404), not as 503.
        var w = new TestWorld();
        await w.Published();
        var source = await w.LessonSources.VerifySourceAsync(w.School, w.PracticalLesson, w.Instructor, default);
        var unknown = Expect.ThrowsBusinessAsync(async () =>
            await w.PracticalJournal.PracticalAsync(
                null,
                new(
                    w.School,
                    w.Enrollment,
                    Guid.NewGuid(),
                    w.ProgramVersion,
                    source.SourceSnapshotId,
                    60,
                    12,
                    [w.Topic]
                ),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        Assert.That(unknown.HttpStatus(), Is.EqualTo(404));
        w.SourceAvailable = false;
        var outage = Expect.ThrowsBusinessAsync(async () =>
            await w.PracticalJournal.PracticalAsync(
                null,
                new(
                    w.School,
                    w.Enrollment,
                    w.PracticalLesson,
                    w.ProgramVersion,
                    source.SourceSnapshotId,
                    60,
                    12,
                    [w.Topic]
                ),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        Assert.That((outage.HttpStatus(), outage.Reason.Code), Is.EqualTo((503, "SOURCE_UNAVAILABLE")));
    }

    [Test]
    public async Task A_party_that_confirmed_cannot_dispute_the_same_version_and_the_state_is_kept()
    {
        // AC-032: once a party has confirmed, its confirmation is no longer pending; a later dispute is rejected.
        var w = new TestWorld();
        await w.Published();
        var record = await w.Practical();
        var learnerConfirmed = (
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        var refused = Expect.ThrowsBusinessAsync(async () =>
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                learnerConfirmed.Revision,
                ResponseKind.Dispute,
                "Changed my mind",
                Guid.NewGuid(),
                w.Learner,
                default
            )
        );
        Assert.That(refused.Reason.Code, Is.EqualTo("CONFIRMATION_NOT_PENDING"));
        var again = Expect.ThrowsBusinessAsync(async () =>
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                learnerConfirmed.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Learner,
                default
            )
        );
        Assert.That((again.HttpStatus(), again.Reason.Code), Is.EqualTo((409, "CONFIRMATION_NOT_PENDING")));
        var kept = await w.PracticalJournal.PracticalReadAsync(w.School, record.RecordId, w.Admin, default);
        Assert.That(kept.Revision, Is.EqualTo(learnerConfirmed.Revision));
        Assert.That(kept.Status, Is.EqualTo("Pending"));
        Assert.That(kept.Responses, Has.Length.EqualTo(1));
        // The other party is still pending and may dispute.
        var disputed = (
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                record.RecordId,
                kept.Revision,
                ResponseKind.Dispute,
                "Distance is incorrect",
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(disputed.Status, Is.EqualTo("Disputed"));
        // A fully confirmed version keeps its credited hours when either party later tries to dispute.
        var w2 = new TestWorld();
        await w2.Published();
        var confirmed = await w2.Practical(true);
        foreach (var actor in new[] { w2.Learner, w2.Instructor })
        {
            Assert.That(
                Expect
                    .ThrowsBusinessAsync(async () =>
                        await w2.PracticalConfirmations.RespondAsync(
                            w2.School,
                            confirmed.RecordId,
                            confirmed.Revision,
                            ResponseKind.Dispute,
                            "Late dispute",
                            Guid.NewGuid(),
                            actor,
                            default
                        )
                    )
                    .Reason.Code,
                Is.EqualTo("CONFIRMATION_NOT_PENDING")
            );
        }

        Assert.That(
            (await w2.Readiness.ProgressAsync(w2.School, w2.Enrollment, w2.Learner, default)).PracticalMinutes,
            Is.EqualTo(60)
        );
    }

    [Test]
    public async Task Shorter_teaching_duration_needs_explanation_and_invalid_topics_do_not_persist()
    {
        var w = new TestWorld();
        await w.Published();
        var source = await w.LessonSources.VerifySourceAsync(w.School, w.PracticalLesson, w.Instructor, default);
        var input = new PracticalFactsDto(
            w.School,
            w.Enrollment,
            w.PracticalLesson,
            w.ProgramVersion,
            source.SourceSnapshotId,
            50,
            2,
            [w.Topic]
        );
        Assert.ThrowsAsync<UnprocessableEntityException>(async () =>
            await w.PracticalJournal.PracticalAsync(null, input, Guid.NewGuid(), w.Instructor, default)
        );
        Expect.ThrowsBusinessAsync(async () =>
            await w.PracticalJournal.PracticalAsync(
                null,
                input with
                {
                    DurationExplanation = "Break",
                    TopicIds = [Guid.NewGuid()],
                },
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        Assert.That(w.Memory.Rows.OfType<PracticalTrainingRecord>(), Is.Empty);
        var accepted = await w.PracticalJournal.PracticalAsync(
            null,
            input with
            {
                DurationExplanation = "Break excluded",
            },
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        Assert.That(accepted.Value.Facts.TrainingMinutes, Is.EqualTo(50));
    }

    [TestCase(Attendance.Present, 60)]
    [TestCase(Attendance.Absent, 0)]
    public async Task Theory_requires_explicit_teacher_confirmation(Attendance attendance, int expected)
    {
        var w = new TestWorld();
        await w.Published();
        var record = await w.Theory(false, attendance);
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).TheoryMinutes,
            Is.Zero
        );
        Expect.ThrowsBusinessAsync(async () =>
            await w.TheoryJournal.TheoryReadAsync(w.School, record.RecordId, w.Learner, default)
        );
        var confirmed = (
            await w.TheoryConfirmations.ConfirmTheoryAsync(
                w.School,
                record.RecordId,
                record.Revision,
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(confirmed.ConfirmedBy, Is.EqualTo(w.TeacherUser));
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).TheoryMinutes,
            Is.EqualTo(expected)
        );
        var corrected = (
            await w.TheoryJournal.TheoryAsync(
                record.RecordId,
                record.Facts with
                {
                    ExpectedRevision = confirmed.Revision,
                    CorrectionReason = "Correct attendance",
                    AttendanceRows = [new(w.Enrollment, w.Student, Attendance.Absent)],
                },
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(corrected.ConfirmedAt, Is.Null);
        Assert.That(corrected.FactVersion, Is.EqualTo(2));
    }

    [Test]
    public async Task Wrong_or_unavailable_historical_roster_cannot_confirm()
    {
        var w = new TestWorld();
        await w.Published();
        var record = await w.Theory();
        w.RosterOverride = new(w.Group, w.School, 1, [new(w.Enrollment, Guid.NewGuid())]);
        Expect.ThrowsBusinessAsync(async () =>
            await w.TheoryConfirmations.ConfirmTheoryAsync(
                w.School,
                record.RecordId,
                record.Revision,
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        Assert.That(w.Memory.Rows.OfType<TheoryRecordVersion>().Single().ConfirmedAt, Is.Null);
    }

    [Test]
    public async Task Source_correction_withdraws_credit_and_terminally_invalidates_readiness()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with
        {
            LessonRevision = 2,
            ActualEnd = w.Sources[w.PracticalLesson].ActualEnd!.Value.AddMinutes(-10),
        };
        var progress = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(progress.PracticalMinutes, Is.Zero);
        var readiness = (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single();
        Assert.That(readiness.Invalidated, Is.True);
        Assert.That(
            w.Memory.Rows.OfType<ReadinessDecision>().Single(x => x.Id == approval.DecisionId).InvalidatedAt,
            Is.Not.Null
        );
    }

    [Test]
    public async Task Readiness_decision_history_keeps_invalidated_decisions_readable()
    {
        // R.25 / AC-064: the history lists every decision with actor, time, reason and its later invalidation.
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        var current = (
            await w.ReadinessDecisions.ReadinessDecisionsAsync(w.School, w.Enrollment, w.Admin, default)
        ).Single();
        Assert.That(
            (current.DecisionId, current.Decision, current.Current, current.Reason),
            Is.EqualTo((approval.DecisionId!.Value, Decision.Approved, true, "Observed synthetic competence"))
        );
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with
        {
            LessonRevision = 2,
            ActualEnd = w.Sources[w.PracticalLesson].ActualEnd!.Value.AddMinutes(-10),
        };
        await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        var history = await w.ReadinessDecisions.ReadinessDecisionsAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(history.Single().Current, Is.False);
        Assert.That(history.Single().InvalidatedAt, Is.Not.Null);
        Assert.That(history.Single().InvalidationReason, Is.Not.Empty);
        // Someone without access to the enrollment learns nothing.
        Assert.That(
            Expect
                .ThrowsBusinessAsync(async () =>
                    await w.ReadinessDecisions.ReadinessDecisionsAsync(
                        w.School,
                        w.Enrollment,
                        w.Instructor with
                        {
                            TeacherId = Guid.NewGuid(),
                            UserId = Guid.NewGuid(),
                        },
                        default
                    )
                )
                .HttpStatus(),
            Is.EqualTo(404)
        );
    }

    [Test]
    public async Task Held_result_exposes_the_authoritative_invalidation_time_and_review_must_echo_it_exactly()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        var assessed = (
            await w.Assessments.AssessAsync(
                new(w.School, w.Enrollment, w.FinalDefinition, 8, w.Clock.Now, approval.DecisionId),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(assessed.ReadinessInvalidatedAt, Is.Null);
        w.Clock.Now = w.Clock.Now.AddMinutes(5);
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with
        {
            LessonRevision = 2,
            ActualEnd = w.Sources[w.PracticalLesson].ActualEnd!.Value.AddMinutes(-10),
        };
        var held = (await w.Assessments.AssessmentsAsync(w.School, w.Enrollment, w.Admin, default)).Single();
        var invalidatedAt = w
            .Memory.Rows.OfType<ReadinessDecision>()
            .Single(x => x.Id == approval.DecisionId)
            .InvalidatedAt;
        Assert.That(held.Status, Is.EqualTo(ResultStatus.ReviewRequired));
        Assert.That(invalidatedAt, Is.Not.Null);
        Assert.That(
            held.ReadinessInvalidatedAt,
            Is.EqualTo(invalidatedAt),
            "the read contract must expose the exact authoritative timestamp"
        );
        var readiness = (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single();
        Assert.That(readiness.Invalidated, Is.True);
        var wrong = Expect.ThrowsBusinessAsync(async () =>
            await w.AssessmentCorrections.CorrectAssessmentAsync(
                w.School,
                held.AssessmentId,
                new(
                    held.Revision,
                    held.Mark,
                    ResultStatus.Recorded,
                    "Reviewed",
                    ReviewedInvalidationAt: invalidatedAt!.Value.AddTicks(1)
                ),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        Assert.That(wrong.Reason.Code, Is.EqualTo("EXACT_HISTORICAL_REVIEW_REQUIRED"));
        var reviewed = (
            await w.AssessmentCorrections.CorrectAssessmentAsync(
                w.School,
                held.AssessmentId,
                new(
                    held.Revision,
                    held.Mark,
                    ResultStatus.Recorded,
                    "Reviewed after readiness invalidation",
                    ReviewedInvalidationAt: held.ReadinessInvalidatedAt
                ),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(reviewed.Status, Is.EqualTo(ResultStatus.Recorded));
        Assert.That(reviewed.ReviewedInvalidationAt, Is.EqualTo(invalidatedAt));
        var history = await w.Assessments.AssessmentHistoryAsync(w.School, held.AssessmentId, w.Admin, default);
        Assert.That(history.Select(x => x.Version), Is.EqualTo(new[] { 1, 2 }));
        Assert.That(history[1].ReviewedInvalidationAt, Is.EqualTo(invalidatedAt));
    }

    [Test]
    public async Task Owner_outage_blocks_the_use_of_an_approval_and_recovery_restores_it()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.SourceAvailable = false;
        var held = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(held.SourcesVerified, Is.False);
        Assert.That(held.PracticalMinutes, Is.Zero);
        var refused = Expect.ThrowsBusinessAsync(async () => await AssessAsync(w, approval));
        Assert.That(refused.Reason.Code, Is.EqualTo("CURRENT_READINESS_APPROVAL_REQUIRED"));
        w.SourceAvailable = true;
        var restored = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(restored.PracticalMinutes, Is.EqualTo(60));
        Assert.That(
            (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single().Invalidated,
            Is.False
        );
        Assert.That((await AssessAsync(w, approval)).Value.Status, Is.EqualTo(ResultStatus.Recorded));
    }

    [Test]
    public async Task An_approval_is_not_shown_as_one_while_its_lessons_cannot_be_verified()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        await w.Approved();
        Assert.That(
            (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single().Status,
            Is.EqualTo("Approved")
        );

        w.SourceAvailable = false;
        var held = (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single();

        Assert.Multiple(() =>
        {
            Assert.That(held.Status, Is.EqualTo("ReevaluationRequired"));
            Assert.That(held.Decision, Is.EqualTo(Decision.Approved));
            Assert.That(held.Invalidated, Is.False);
            Assert.That(held.DecisionInvalidatedAt, Is.Null);
        });

        w.SourceAvailable = true;
        Assert.That(
            (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single().Status,
            Is.EqualTo("Approved")
        );
    }

    [Test]
    public async Task Lesson_that_disappeared_withdraws_the_approval_once_even_when_an_outage_came_first()
    {
        var (w, _) = await ApprovedLearner();
        w.SourceAvailable = false;
        await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
        w.SourceAvailable = true;
        w.Sources.Remove(w.PracticalLesson);
        await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(Approval(w).InvalidationReason, Is.EqualTo("SOURCE_UNAVAILABLE"));
        var dependency = w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision;
        await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision, Is.EqualTo(dependency));
    }

    [Test]
    public async Task Lesson_changed_during_an_outage_withdraws_the_approval_after_it()
    {
        var (w, _) = await ApprovedLearner();
        w.SourceAvailable = false;
        await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        w.SourceAvailable = true;
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with { LessonRevision = 2 };
        await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(Approval(w).InvalidationReason, Is.EqualTo("SCHEDULING_SOURCE_CHANGED"));
    }

    private static Task<CommandOutcome<AssessmentDto>> AssessAsync(TestWorld w, ReadinessDto approval)
    {
        return w.Assessments.AssessAsync(
            new(w.School, w.Enrollment, w.FinalDefinition, 8, w.Clock.Now, approval.DecisionId),
            Guid.NewGuid(),
            w.Instructor,
            default
        );
    }

    [Test]
    public async Task Readiness_requires_current_prerequisites_and_a_separate_assessor()
    {
        var w = new TestWorld();
        await w.Published();
        var incomplete = (
            await w.Readiness.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        Assert.That(incomplete.FormalStatus, Is.EqualTo(FormalStatus.Incomplete));
        Expect.ThrowsBusinessAsync(async () =>
            await w.ReadinessDecisions.DecideAsync(
                w.School,
                w.Enrollment,
                new(incomplete.EvaluationId, Decision.Approved, "Not enough", incomplete.Revision),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        );
        var declined = (
            await w.ReadinessDecisions.DecideAsync(
                w.School,
                w.Enrollment,
                new(incomplete.EvaluationId, Decision.NotApproved, "Needs practice", incomplete.Revision),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(declined.Decision, Is.EqualTo(Decision.NotApproved));
        await w.Practical(true);
        await w.Theory(true);
        var evaluation = (
            await w.Readiness.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        Assert.That(evaluation.Status, Is.EqualTo("AwaitingAssessor"));
        Expect.ThrowsBusinessAsync(async () =>
            await w.ReadinessDecisions.DecideAsync(
                w.School,
                w.Enrollment,
                new(evaluation.EvaluationId, Decision.Approved, "Admin cannot assess", evaluation.Revision),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        );
        var approved = (
            await w.ReadinessDecisions.DecideAsync(
                w.School,
                w.Enrollment,
                new(evaluation.EvaluationId, Decision.Approved, "Competence observed", evaluation.Revision),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(approved.Status, Is.EqualTo("Approved"));
    }

    [Test]
    public async Task End_to_end_completion_and_manual_declaration_never_send_external_data()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        var assessment = (
            await w.Assessments.AssessAsync(
                new(w.School, w.Enrollment, w.FinalDefinition, 8, w.Clock.Now, approval.DecisionId),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(assessment.Status, Is.EqualTo(ResultStatus.Recorded));
        Assert.That(assessment.Outcome, Is.EqualTo(Outcome.Passed));
        var prepared = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.CompletionReport),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        Assert.That(prepared.Status, Is.EqualTo(EvidenceStatus.Ready));
        var read = await w.Evidence.EvidenceAsync(w.School, prepared.SnapshotId, w.Admin, default);
        Assert.That(read.Current, Is.True);
        Assert.That(
            Expect
                .ThrowsBusinessAsync(async () =>
                    await w.Evidence.EvidenceAsync(w.School, prepared.SnapshotId, w.Learner, default)
                )!
                .HttpStatus(),
            Is.EqualTo(403),
            "the journal and the completion report are administrator documents"
        );
        Assert.That(
            Expect
                .ThrowsBusinessAsync(async () =>
                    await w.Evidence.EvidenceAsync(w.School, prepared.SnapshotId, w.Instructor, default)
                )!
                .HttpStatus(),
            Is.EqualTo(403)
        );
        var completion = await w.Evidence.CompletionAsync(w.School, w.Enrollment, default);
        Assert.That(completion.SnapshotId, Is.EqualTo(prepared.SnapshotId));
        await w.DecideReport(prepared);
        var declaration = await w.Evidence.DeclareAsync(
            w.School,
            w.Enrollment,
            new(prepared.SnapshotId, "Administrator reports manual handoff"),
            Guid.NewGuid(),
            w.Admin,
            default
        );
        Assert.That(declaration.Value.SnapshotId, Is.EqualTo(prepared.SnapshotId));
        Assert.That(w.Memory.Rows.OfType<ReportingDeclaration>().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Reporting_declarations_are_listed_for_administrators_only_and_a_replay_does_not_duplicate_them()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        await w.Assessments.AssessAsync(
            new(w.School, w.Enrollment, w.FinalDefinition, 8, w.Clock.Now, approval.DecisionId),
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        var prepared = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.CompletionReport),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        var operation = Guid.NewGuid();
        var request = new DeclareReportingCommand(prepared.SnapshotId, "Administrator reports manual handoff");
        // AC-080: neither a ready snapshot nor the use of a document stands for the review before a publication.
        await w.DecideReport(prepared, "CurrentUse");
        var unpublished = Expect.ThrowsBusinessAsync(async () =>
            await w.Evidence.DeclareAsync(w.School, w.Enrollment, request, Guid.NewGuid(), w.Admin, default)
        );
        Assert.That(
            (unpublished.HttpStatus(), unpublished.Reason.Code),
            Is.EqualTo((422, "PUBLISHED_COMPLETION_REPORT_REQUIRED"))
        );
        Assert.That(w.Memory.Rows.OfType<ReportingDeclaration>(), Is.Empty);
        await w.DecideReport(prepared);
        var first = await w.Evidence.DeclareAsync(w.School, w.Enrollment, request, operation, w.Admin, default);
        var replay = await w.Evidence.DeclareAsync(w.School, w.Enrollment, request, operation, w.Admin, default);
        var listed = await w.Evidence.DeclarationsAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.That(listed.Select(x => x.DeclarationId), Is.EqualTo(new[] { first.Value.DeclarationId }));
        Assert.That(replay.Value.DeclarationId, Is.EqualTo(first.Value.DeclarationId));
        Assert.That(listed[0].Statement, Is.EqualTo("Administrator reports manual handoff"));
        Expect.ThrowsBusinessAsync(async () =>
            await w.Evidence.DeclarationsAsync(w.School, w.Enrollment, w.Learner, default)
        );
    }

    [Test]
    public async Task A_report_whose_publication_was_withdrawn_cannot_be_declared_until_it_is_published_again()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        await w.Assessments.AssessAsync(
            new(w.School, w.Enrollment, w.FinalDefinition, 8, w.Clock.Now, approval.DecisionId),
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        var prepared = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.CompletionReport),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        var request = new DeclareReportingCommand(prepared.SnapshotId, "Administrator reports manual handoff");
        await w.DecideReport(prepared);
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        // AC-080: the withdrawal is recorded as told, whatever the state of the evidence.
        var withdrawal = await w.DecideReport(prepared, "Withdrawal");
        Assert.That(withdrawal.Status, Is.EqualTo("Accepted"));
        var refused = Expect.ThrowsBusinessAsync(async () =>
            await w.Evidence.DeclareAsync(w.School, w.Enrollment, request, Guid.NewGuid(), w.Admin, default)
        );
        Assert.That(
            (refused.HttpStatus(), refused.Reason.Code),
            Is.EqualTo((422, "PUBLISHED_COMPLETION_REPORT_REQUIRED"))
        );
        Assert.That(w.Memory.Rows.OfType<ReportingDeclaration>(), Is.Empty);
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        await w.DecideReport(prepared);
        var declared = await w.Evidence.DeclareAsync(w.School, w.Enrollment, request, Guid.NewGuid(), w.Admin, default);
        Assert.That(declared.Value.SnapshotId, Is.EqualTo(prepared.SnapshotId));
    }

    [Test]
    public async Task Missing_confirmations_make_journal_incomplete_and_stale_ready_is_not_current()
    {
        var w = new TestWorld();
        await w.Published();
        var practical = await w.Practical();
        var journal = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.Journal),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        Assert.That(journal.Status, Is.EqualTo(EvidenceStatus.Incomplete));
        Assert.That(journal.Checks.Any(x => x.Outcome == CheckOutcome.Unsatisfied), Is.True);
        var a = (
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                practical.RecordId,
                practical.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        var b = (
            await w.PracticalConfirmations.RespondAsync(
                w.School,
                practical.RecordId,
                a.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        var ready = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.Journal),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        Assert.That(ready.Status, Is.EqualTo(EvidenceStatus.Ready));
        await w.PracticalJournal.PracticalAsync(
            b.RecordId,
            b.Facts with
            {
                ExpectedRevision = b.Revision,
                CorrectionReason = "Check original distance",
                DistanceKm = 13,
            },
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        Assert.That((await w.Evidence.EvidenceAsync(w.School, ready.SnapshotId, w.Admin, default)).Current, Is.False);
    }

    [Test]
    public async Task Assessment_versions_keep_history_and_annulment_is_not_failure()
    {
        var w = new TestWorld();
        await w.Published();
        var first = (
            await w.Assessments.AssessAsync(
                new(w.School, w.Enrollment, w.MidtermDefinition, 8, w.Clock.Now),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        var corrected = (
            await w.AssessmentCorrections.CorrectAssessmentAsync(
                w.School,
                first.AssessmentId,
                new(first.Revision, 9, ResultStatus.Recorded, "Corrected grade"),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(corrected.Version, Is.EqualTo(2));
        var annulled = (
            await w.AssessmentCorrections.CorrectAssessmentAsync(
                w.School,
                first.AssessmentId,
                new(corrected.Revision, 9, ResultStatus.Annulled, "Invalid assessment evidence"),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        Assert.That(annulled.Outcome, Is.EqualTo(Outcome.Passed));
        Assert.That(annulled.Status, Is.EqualTo(ResultStatus.Annulled));
        var current = await w.Assessments.AssessmentsAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(current.Single().Version, Is.EqualTo(3));
        Assert.That(w.Memory.Rows.OfType<AssessmentResultVersion>().Count(), Is.EqualTo(3));
        var history = await w.Assessments.AssessmentHistoryAsync(w.School, first.AssessmentId, w.Learner, default);
        Assert.That(history, Has.Length.EqualTo(3));
        Assert.That(history.Count(x => x.Current), Is.EqualTo(1));
        Assert.That(history[0].CorrectionReason, Is.Null);
    }

    [Test]
    public async Task Programme_missing_policy_or_association_cannot_award_credit()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        w.PolicyAvailable = false;
        var progress = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(progress.PracticalMinutes, Is.Zero);
        Assert.That(progress.SourcesVerified, Is.False);
        var evidence = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.Journal),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        Assert.That(evidence.Status, Is.EqualTo(EvidenceStatus.Incomplete));
    }

    [Test]
    public async Task Prospective_programme_validation_does_not_require_existing_association()
    {
        var w = new TestWorld();
        await w.Published();
        w.AssociationAvailable = false;
        var result = await w.PlanningEvidence.ApplicabilityAsync(
            new(w.School, w.Enrollment, w.Group, w.ProgramVersion),
            default
        );
        Assert.That(result.Allowed, Is.True);
    }

    [TestCase("draft")]
    [TestCase("retired")]
    [TestCase("not yet effective")]
    [TestCase("expired")]
    public async Task A_programme_version_that_is_not_available_is_not_applicable(string state)
    {
        // AC-005: School refuses the association on this answer.
        var w = new TestWorld();
        await w.Published();
        w.AssociationAvailable = false;
        var version = w.Memory.Rows.OfType<TrainingProgramVersion>().Single(x => x.Id == w.ProgramVersion);
        var today = DateOnly.FromDateTime(w.Clock.Now.UtcDateTime);
        switch (state)
        {
            case "draft":
                version.Status = ProgramStatus.Draft;
                break;
            case "retired":
                version.Status = ProgramStatus.Retired;
                break;
            case "not yet effective":
                version.EffectiveFrom = today.AddDays(2);
                break;
            default:
                version.EffectiveTo = today.AddDays(-2);
                break;
        }

        var result = await w.PlanningEvidence.ApplicabilityAsync(
            new(w.School, w.Enrollment, w.Group, w.ProgramVersion),
            default
        );
        Assert.That(result.Allowed, Is.False);
    }

    [Test]
    public async Task Planner_uses_versioned_session_policy_and_separates_existing_allocations_from_credit()
    {
        var w = new TestWorld();
        await w.Published();
        var input = new DraftInputsDto(
            w.School,
            w.ProgramVersion,
            [w.Enrollment],
            [],
            [w.Teacher],
            [w.Vehicle],
            new(2026, 11, 25),
            new(2026, 11, 25),
            Windows: [new(w.Clock.Now.AddDays(1), w.Clock.Now.AddDays(1).AddHours(2))]
        );
        var plan = await w.Planning.PlanAsync(new(input, w.AdminUser), default);
        Assert.That(plan.Demands.Single().DurationMinutes, Is.EqualTo(60));
        Assert.That(plan.Demands.Single().Options.Length, Is.EqualTo(2));
        var repeat = await w.Planning.PlanAsync(new(input, w.AdminUser), default);
        Assert.That(repeat.Version, Is.EqualTo(plan.Version));
        w.Allocated = [new(w.PracticalLesson, TrainingKind.Practical, w.Enrollment, null, 60, "Scheduled")];
        var covered = await w.Planning.PlanAsync(new(input, w.AdminUser), default);
        Assert.That(covered.Demands, Is.Empty);
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.Zero
        );
        var groupPlan = await w.Planning.PlanAsync(
            new(input with { EnrollmentIds = [], GroupIds = [w.Group] }, w.AdminUser),
            default
        );
        Assert.That(groupPlan.Demands.Single().Kind, Is.EqualTo(TrainingKind.Theory));
    }

    [Test]
    public async Task Unverified_or_expired_programme_version_is_a_draft_issue_not_an_outage()
    {
        // AC-054: the draft lacks a verified applicable requirement version; that is a validation issue (422).
        var w = new TestWorld();
        await w.Published();
        var input = new DraftInputsDto(
            w.School,
            w.ProgramVersion,
            [w.Enrollment],
            [],
            [w.Teacher],
            [w.Vehicle],
            new(2026, 11, 25),
            new(2026, 11, 25),
            Windows: [new(w.Clock.Now.AddDays(1), w.Clock.Now.AddDays(1).AddHours(2))]
        );
        var version = w.Memory.Rows.OfType<TrainingProgramVersion>().Single(x => x.Id == w.ProgramVersion);
        foreach (
            var change in new Action[]
            {
                () => version.LegalBasisVerified = false,
                () =>
                {
                    version.LegalBasisVerified = true;
                    version.EffectiveTo = DateOnly.FromDateTime(w.Clock.Now.UtcDateTime).AddDays(-1);
                },
            }
        )
        {
            change();
            var error = Expect.ThrowsBusinessAsync(async () =>
                await w.Planning.PlanAsync(new(input, w.AdminUser), default)
            );
            Assert.That((error.HttpStatus(), error.Reason.Code), Is.EqualTo((422, "PROGRAMME_VERSION_UNVERIFIED")));
            var groups = Expect.ThrowsBusinessAsync(async () =>
                await w.Planning.PlanAsync(
                    new(input with { EnrollmentIds = [], GroupIds = [w.Group] }, w.AdminUser),
                    default
                )
            );
            Assert.That(groups.Reason.Code, Is.EqualTo("PROGRAMME_VERSION_UNVERIFIED"));
        }
    }

    [Test]
    public async Task Integration_duplicate_out_of_order_and_malformed_old_sources_never_recredit()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        var event1 = new IntegrationMessage(
            Guid.NewGuid(),
            "LessonCompleted",
            1,
            "scheduling",
            w.School,
            w.PracticalLesson,
            1,
            w.Clock.Now,
            "event-1",
            "{}"
        );
        await w.Events.ConsumeAsync(event1, default);
        await w.Events.ConsumeAsync(event1, default);
        Assert.That(w.Memory.Rows.OfType<InboxMessage>().Count(), Is.EqualTo(1));
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with
        {
            LessonRevision = 2,
            PhysicallyCompleted = false,
            SourceValid = false,
            ActualStart = null,
            ActualEnd = null,
        };
        await w.Events.ConsumeAsync(event1 with { EventId = Guid.NewGuid(), AggregateVersion = 2 }, default);
        var revision = w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision;
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with
        {
            LessonRevision = 1,
            ActualStart = w.Clock.Now,
            ActualEnd = null,
        };
        await w.Events.ConsumeAsync(event1 with { EventId = Guid.NewGuid() }, default);
        Assert.That(w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision, Is.EqualTo(revision));
        Assert.That(w.Memory.Rows.OfType<LessonSourceState>().Single().Freshness, Is.EqualTo(Freshness.Current));
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.Zero
        );
    }

    [Test]
    public async Task A_conflicting_source_is_held_once_however_often_it_is_read_again()
    {
        var w = new TestWorld();
        await w.Published();
        await w.Practical(true);
        // The same revision with another body: the lesson waits for reconciliation.
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with { VehicleId = Guid.NewGuid() };
        var first = Expect.ThrowsBusinessAsync(async () =>
            await w.LessonSources.VerifySourceAsync(w.School, w.PracticalLesson, w.Instructor, default)
        );
        Assert.That((first.HttpStatus(), first.Reason.Code), Is.EqualTo((503, "SOURCE_RECONCILIATION_REQUIRED")));
        var state = w.Memory.Rows.OfType<LessonSourceState>().Single(x => x.LessonId == w.PracticalLesson);
        Assert.That(state.Freshness, Is.EqualTo(Freshness.ReconciliationPending));
        var revision = w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision;
        var rows = w.Memory.Rows.Count;

        var again = Expect.ThrowsBusinessAsync(async () =>
            await w.LessonSources.VerifySourceAsync(w.School, w.PracticalLesson, w.Instructor, default)
        );

        Assert.That(again.Reason.Code, Is.EqualTo("SOURCE_RECONCILIATION_REQUIRED"));
        Assert.That(w.Memory.Rows.OfType<StudentTraining>().Single().DependencyRevision, Is.EqualTo(revision));
        Assert.That(w.Memory.Rows.Count, Is.EqualTo(rows));
    }

    private static async Task<(TestWorld World, IntegrationMessage Started)> ApprovedLearner()
    {
        var w = new TestWorld();
        await w.Published();
        var started = new IntegrationMessage(
            Guid.NewGuid(),
            "StudentEnrollmentStarted",
            1,
            "school",
            w.School,
            w.Enrollment,
            1,
            w.Clock.Now,
            "enrollment-1",
            "{}"
        );
        await w.Events.ConsumeAsync(started, default);
        await w.Practical(true);
        await w.Theory(true);
        var evaluation = (
            await w.Readiness.EvaluateAsync(
                w.School,
                w.Enrollment,
                new(w.FinalDefinition),
                Guid.NewGuid(),
                w.Learner,
                default
            )
        ).Value;
        await w.ReadinessDecisions.DecideAsync(
            w.School,
            w.Enrollment,
            new(evaluation.EvaluationId, Decision.Approved, "Competence observed", evaluation.Revision),
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        return (w, started);
    }

    private static ReadinessDecision Approval(TestWorld w, Guid? enrollment = null)
    {
        return w
            .Memory.Rows.OfType<ReadinessDecision>()
            .Single(x => x.Decision == Decision.Approved && x.EnrollmentId == (enrollment ?? w.Enrollment));
    }

    private static IntegrationMessage AuthorityChanged(TestWorld w, IntegrationMessage started, long revision)
    {
        w.SchoolRevision = revision;
        return started with
        {
            EventId = Guid.NewGuid(),
            EventType = "SchoolLearningAuthorityChanged",
            AggregateId = w.School,
            AggregateVersion = revision,
        };
    }

    [Test]
    public async Task School_change_that_does_not_concern_the_enrollment_keeps_its_approval_even_across_missed_revisions()
    {
        // AC-067/AC-081: another learner joining a group, a permission grant or any other School revision is not a change to
        // this learner's prerequisites. Several revisions arriving at once must not escalate to a historical review either.
        var (w, started) = await ApprovedLearner();
        var foreign = AuthorityChanged(w, started, 4);
        await w.Events.ConsumeAsync(foreign, default);
        await w.Events.ConsumeAsync(foreign, default);
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
        Assert.That(w.Memory.Rows.OfType<LearningAuditEvent>().Count(x => x.Action == "ReadinessInvalidated"), Is.Zero);
        Assert.That(w.Memory.Rows.OfType<SchoolSourceState>().Single().Revision, Is.EqualTo(4));
    }

    [Test]
    public async Task Change_of_the_enrollment_itself_withdraws_its_approval_prospectively_and_only_once()
    {
        var (w, started) = await ApprovedLearner();
        w.EnrollmentRevision = 2;
        await w.Events.ConsumeAsync(AuthorityChanged(w, started, 2), default);
        var approval = Approval(w);
        Assert.That(approval.InvalidationReason, Is.EqualTo("ENROLLMENT_SOURCE_CHANGED"));
        Assert.That(approval.InvalidationScope, Is.EqualTo(InvalidationScope.ProspectiveOnly));
        await w.Events.ConsumeAsync(AuthorityChanged(w, started, 3), default);
        Assert.That(
            w.Memory.Rows.OfType<LearningAuditEvent>().Count(x => x.Action == "ReadinessInvalidated"),
            Is.EqualTo(1)
        );
    }

    [Test]
    public async Task Change_of_one_enrollment_withdraws_only_its_own_approval_among_learners_of_the_same_school()
    {
        // AC-067 "the affected approval", AC-081 isolated enrollments: two approved learners, School changes only the second.
        var (w, started) = await ApprovedLearner();
        await w.ApprovedPeer();
        Assert.That(Approval(w, w.PeerEnrollment).InvalidatedAt, Is.Null);
        Assert.That(
            Approval(w).InvalidatedAt,
            Is.Null,
            "The second learner's own evidence must not touch the first approval."
        );
        w.PeerEnrollmentRevision = 2;
        await w.Events.ConsumeAsync(AuthorityChanged(w, started, 2), default);
        var affected = Approval(w, w.PeerEnrollment);
        Assert.That(affected.InvalidationReason, Is.EqualTo("ENROLLMENT_SOURCE_CHANGED"));
        Assert.That(affected.InvalidationScope, Is.EqualTo(InvalidationScope.ProspectiveOnly));
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
        var invalidations = w
            .Memory.Rows.OfType<LearningAuditEvent>()
            .Where(x => x.Action == "ReadinessInvalidated")
            .ToArray();
        Assert.That(invalidations.Select(x => x.TargetId), Is.EqualTo(new[] { affected.Id }));
        // The first learner's own change is still noticed afterwards, and the peer's withdrawn approval is not withdrawn twice.
        w.EnrollmentRevision = 2;
        await w.Events.ConsumeAsync(AuthorityChanged(w, started, 3), default);
        Assert.That(Approval(w).InvalidationReason, Is.EqualTo("ENROLLMENT_SOURCE_CHANGED"));
        Assert.That(
            w.Memory.Rows.OfType<LearningAuditEvent>().Count(x => x.Action == "ReadinessInvalidated"),
            Is.EqualTo(2)
        );
    }

    [Test]
    public async Task Approver_losing_assessor_authority_withdraws_the_approval_they_gave()
    {
        var (w, started) = await ApprovedLearner();
        w.GrantAssessor = false;
        await w.Events.ConsumeAsync(AuthorityChanged(w, started, 2), default);
        Assert.That(Approval(w).InvalidationReason, Is.EqualTo("APPROVAL_AUTHORITY_OR_POLICY_UNVERIFIED"));
    }

    [Test]
    public async Task School_outage_during_revalidation_leaves_approvals_and_the_observed_revision_untouched()
    {
        var (w, started) = await ApprovedLearner();
        var message = AuthorityChanged(w, started, 2);
        w.AuthorityAvailable = false;
        Expect.ThrowsBusinessAsync(async () => await w.Events.ConsumeAsync(message, default));
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
        Assert.That(
            w.Memory.Rows.OfType<InboxMessage>().Any(x => x.Id == message.EventId),
            Is.False,
            "The message stays undelivered and is retried."
        );
        w.AuthorityAvailable = true;
        await w.Events.ConsumeAsync(message, default);
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
    }

    [Test]
    public async Task School_outage_during_the_approver_check_keeps_the_approval_and_the_event_is_retried()
    {
        var (w, started) = await ApprovedLearner();
        var message = AuthorityChanged(w, started, 2);
        w.ApproverAuthorityAvailable = false;
        var outage = Expect.ThrowsBusinessAsync(async () => await w.Events.ConsumeAsync(message, default));
        Assert.That(outage.HttpStatus(), Is.EqualTo(503));
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
        Assert.That(w.Memory.Rows.OfType<InboxMessage>().Any(x => x.Id == message.EventId), Is.False);
        w.ApproverAuthorityAvailable = true;
        await w.Events.ConsumeAsync(message, default);
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
    }

    [Test]
    public async Task Command_during_the_approver_check_outage_is_refused_and_keeps_the_approval()
    {
        var (w, _) = await ApprovedLearner();
        w.ApproverAuthorityAvailable = false;
        var outage = Expect.ThrowsBusinessAsync(async () =>
            await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)
        );
        Assert.That(outage.HttpStatus(), Is.EqualTo(503));
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
    }

    [Test]
    public async Task Reconciliation_repeats_the_approver_check_after_the_outage()
    {
        // The approver lost the authority while School was unavailable and the event was given up.
        var (w, _) = await ApprovedLearner();
        w.GrantAssessor = false;
        w.ApproverAuthorityAvailable = false;
        Expect.ThrowsBusinessAsync(async () =>
            await w.Events.ReconcileEnrollmentAsync(w.School, w.Enrollment, default)
        );
        Assert.That(Approval(w).InvalidatedAt, Is.Null);
        w.ApproverAuthorityAvailable = true;
        await w.Events.ReconcileEnrollmentAsync(w.School, w.Enrollment, default);
        Assert.That(Approval(w).InvalidationReason, Is.EqualTo("APPROVAL_AUTHORITY_OR_POLICY_UNVERIFIED"));
    }

    [Test]
    public async Task School_events_and_reconciliation_keep_external_enrollment_ownership()
    {
        var w = new TestWorld();
        await w.Published();
        var message = new IntegrationMessage(
            Guid.NewGuid(),
            "StudentEnrollmentStarted",
            1,
            "school",
            w.School,
            w.Enrollment,
            1,
            w.Clock.Now,
            "enrollment-1",
            "{}"
        );
        await w.Events.ConsumeAsync(message, default);
        w.EnrollmentRevision = 2;
        w.EnrollmentStatus = "Withdrawn";
        await w.Events.ConsumeAsync(
            message with
            {
                EventId = Guid.NewGuid(),
                EventType = "StudentEnrollmentEnded",
                AggregateVersion = 2,
            },
            default
        );
        await w.Events.ReconcileEnrollmentAsync(w.School, w.Enrollment, default);
        await w.Events.ConsumeAsync(
            message with
            {
                EventId = Guid.NewGuid(),
                EventType = "SchoolLearningAuthorityChanged",
                AggregateId = w.School,
            },
            default
        );
        Assert.That(w.Memory.Rows.OfType<EnrollmentSourceState>().Single().Status, Is.EqualTo("Withdrawn"));
        Assert.That(w.Memory.Rows.OfType<StudentTraining>().Single().Id, Is.EqualTo(w.Enrollment));
        Expect.ThrowsBusinessAsync(async () =>
            await w.Enrollments.StartAsync(
                new(w.School, w.Enrollment, w.ProgramVersion),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        );
    }
}
