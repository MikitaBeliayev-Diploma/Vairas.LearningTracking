namespace Vairas.LearningTracking.Tests.Database;

[TestFixture, Category("Integration"), NonParallelizable]
public sealed class PostgresTests
{
    private PostgresFixture pg = null!;

    [OneTimeSetUp]
    public async Task Start()
    {
        pg = new();
        await pg.Start();
    }

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (pg is not null)
        {
            await pg.DisposeAsync();
        }
    }

    private TestWorld World()
    {
        return new() { Persistence = pg.Persistence };
    }

    [Test]
    public async Task Same_person_in_two_schools_keeps_programme_and_confirmed_credit_enrollment_specific()
    {
        var first = World();
        var second = new TestWorld(first.Student, first.StudentUser) { Persistence = pg.Persistence };
        await first.Published();
        await second.Published();
        await first.Practical(true);
        var a = await first.Readiness.ProgressAsync(first.School, first.Enrollment, first.Learner, default);
        var b = await second.Readiness.ProgressAsync(second.School, second.Enrollment, second.Learner, default);
        Assert.Multiple(() =>
        {
            Assert.That(a.EnrollmentId, Is.EqualTo(first.Enrollment));
            Assert.That(b.EnrollmentId, Is.EqualTo(second.Enrollment));
            Assert.That(a.PracticalMinutes, Is.EqualTo(60));
            Assert.That(b.PracticalMinutes, Is.Zero);
            Assert.That(b.PracticalDeficitMinutes, Is.EqualTo(60));
            Assert.That(first.ProgramVersion, Is.Not.EqualTo(second.ProgramVersion));
        });
        var denied = Expect.ThrowsBusinessAsync(async () =>
            await first.Readiness.ProgressAsync(first.School, second.Enrollment, first.Learner, default)
        );
        Assert.That(denied!.HttpStatus(), Is.EqualTo(404));
        var unchanged = await first.Readiness.ProgressAsync(first.School, first.Enrollment, first.Learner, default);
        Assert.That(unchanged.PracticalMinutes, Is.EqualTo(60));
    }

    [Test]
    public async Task A_code_that_another_assessment_of_the_programme_already_has_is_refused_as_a_conflict()
    {
        var w = World();
        await w.Published();
        var programme = (await w.Programs.ProgramsAsync(w.School, w.Admin, default)).Single();
        var topic = Guid.NewGuid();
        var curriculum = w.Curriculum(programme.Revision);
        // A new version of the same programme gives a new assessment the code "final", which the first version uses.
        var request = curriculum with
        {
            Topics = [new(topic, "topic-1", "Synthetic topic")],
            Assessments =
            [
                new(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "final",
                    "Another final",
                    TrainingKind.Practical,
                    AssessmentStage.Final,
                    0,
                    10,
                    7,
                    true,
                    [topic],
                    []
                ),
            ],
            Sources = [curriculum.Sources[0] with { SourceId = Guid.NewGuid() }],
        };
        var refused = Expect.ThrowsBusinessAsync(async () =>
            await w.ProgramVersions.SaveVersionAsync(w.Program, null, request, Guid.NewGuid(), w.Admin, default)
        );
        Assert.That(refused.HttpStatus(), Is.EqualTo(409));
        Assert.That(
            await w.Programs.ProgramVersionsAsync(w.School, w.Program, w.Admin, default),
            Has.Length.EqualTo(1)
        );
    }

    [Test]
    public async Task Concurrent_document_release_and_practical_correction_keep_a_historical_decision_and_deny_new_current_use()
    {
        var w = World();
        await w.Published();
        var practical = await w.Practical(true);
        await w.Theory(true);
        var snapshot = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.Journal),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        var operation = Guid.NewGuid();
        var request = new DecideDocumentReleaseCommand(
            w.School,
            w.Enrollment,
            snapshot.SnapshotId,
            snapshot.DependencyRevision,
            Guid.NewGuid(),
            w.AdminUser,
            "PracticalJournal",
            new string('a', 64),
            "Publication"
        );
        var release = w.DocumentReleases.DecideDocumentAsync(operation, request, default);
        var correction = w.PracticalJournal.PracticalAsync(
            practical.RecordId,
            practical.Facts with
            {
                ExpectedRevision = practical.Revision,
                DistanceKm = 22,
                CorrectionReason = "Concurrent factual correction.",
            },
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        await Task.WhenAll(release, correction);
        var result = await release;
        Assert.That(result.Status, Is.AnyOf("Accepted", "Rejected"));
        if (result.Status == "Accepted")
        {
            Assert.That(result.EvaluatedRevision, Is.EqualTo(snapshot.DependencyRevision));
        }
        else
        {
            Assert.That(result.EvaluatedRevision, Is.GreaterThan(snapshot.DependencyRevision));
        }

        Assert.That(
            (
                await w.DocumentReleases.DecideDocumentAsync(
                    Guid.NewGuid(),
                    request with
                    {
                        Purpose = "CurrentUse",
                    },
                    default
                )
            ).Status,
            Is.EqualTo("Rejected")
        );
        Assert.That(
            await w.DocumentReleases.DocumentDecisionAsync(w.School, operation, w.AdminUser, default),
            Is.EqualTo(result)
        );
        await using var scope = w.Scope();
        await using var s = await scope
            .ServiceProvider.GetRequiredService<IUnitOfWork>()
            .BeginTransactionAsync(w.School, false, default);
        Assert.That(
            await scope.ServiceProvider.GetRequiredService<LearningDbContext>().DocumentReleaseDecisions.CountAsync(),
            Is.EqualTo(2)
        );
    }

    [Test]
    public async Task Declaration_finds_the_accepted_publication_of_its_own_snapshot_only()
    {
        // AC-080 on the real schema: the reference to the snapshot, the purposes and the lookup of the publication.
        var w = World();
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
        async Task<TrainingEvidenceDto> Report() =>
            (
                await w.Evidence.PrepareEvidenceAsync(
                    w.School,
                    w.Enrollment,
                    new(EvidenceKind.CompletionReport),
                    Guid.NewGuid(),
                    w.Admin,
                    default
                )
            ).Value;
        async Task<string> Declare(Guid snapshot)
        {
            try
            {
                await w.Evidence.DeclareAsync(
                    w.School,
                    w.Enrollment,
                    new(snapshot, "Reported manually"),
                    Guid.NewGuid(),
                    w.Admin,
                    default
                );
                return "declared";
            }
            catch (UnprocessableEntityException e)
            {
                return e.Reason.Code;
            }
        }
        var published = await Report();
        var unpublished = await Report();
        Assert.That((await w.DecideReport(published)).Status, Is.EqualTo("Accepted"));
        Assert.That((await w.DecideReport(unpublished, "CurrentUse")).Status, Is.EqualTo("Accepted"));
        Assert.That(await Declare(unpublished.SnapshotId), Is.EqualTo("PUBLISHED_COMPLETION_REPORT_REQUIRED"));
        Assert.That(await Declare(published.SnapshotId), Is.EqualTo("declared"));
        // A withdrawn publication no longer stands; publishing the same evidence again restores it.
        var withdrawn = await Report();
        Assert.That((await w.DecideReport(withdrawn)).Status, Is.EqualTo("Accepted"));
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        Assert.That((await w.DecideReport(withdrawn, "Withdrawal")).Status, Is.EqualTo("Accepted"));
        Assert.That(await Declare(withdrawn.SnapshotId), Is.EqualTo("PUBLISHED_COMPLETION_REPORT_REQUIRED"));
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        Assert.That((await w.DecideReport(withdrawn)).Status, Is.EqualTo("Accepted"));
        Assert.That(await Declare(withdrawn.SnapshotId), Is.EqualTo("declared"));
    }

    [Test]
    public async Task Reconciliation_visits_lesson_sources_in_turn_whenever_they_were_last_verified()
    {
        // A lesson that cannot be verified keeps its old time; it must not hold the others back.
        var first = World();
        await first.Published();
        await first.Practical();
        var second = World();
        await second.Published();
        await second.Practical();
        await PostgresFixture.Sql(
            pg.Owner,
            $"UPDATE lesson_source_state SET last_verified_at='2000-01-01T00:00:00Z' WHERE school_id='{first.School}'"
        );
        var queue = new ReconciliationQueueRepository(pg.Delivery);
        var mine = new[] { first.School, second.School };
        var seen = new List<LessonSourceReference>();
        var last = new LessonSourceReference(Guid.Empty, Guid.Empty);
        while (true)
        {
            var page = await queue.ListLessonSourcesAfterAsync(last, 1, default);
            if (page.Length == 0)
            {
                break;
            }

            Assert.That(page, Has.Length.EqualTo(1));
            last = page[0];
            seen.Add(last);
        }

        var visited = seen.Where(x => mine.Contains(x.SchoolId)).ToArray();
        Assert.That(visited.Select(x => x.SchoolId), Is.EquivalentTo(mine));
        Assert.That(seen, Is.Unique);
    }

    [Test]
    public async Task Canonical_schema_migrates_and_runtime_has_no_unscoped_access()
    {
        await using var db = pg.OwnerDb();
        await db.Database.MigrateAsync();
        Assert.That((await db.Database.GetAppliedMigrationsAsync()).Count(), Is.EqualTo(8));
        Assert.That(await PostgresFixture.Scalar(pg.Runtime, "SELECT count(*) FROM training_program"), Is.EqualTo(0L));
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(pg.Runtime, "CREATE TABLE forbidden(id integer)")
        );
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(pg.Delivery, "SELECT * FROM practical_record_version")
        );
        Assert.That(
            await PostgresFixture.Scalar(
                pg.Owner,
                "SELECT count(*) FROM pg_tables WHERE schemaname='public' AND tablename<>'__EFMigrationsHistory'"
            ),
            Is.EqualTo(39L)
        );
    }

    [Test]
    public async Task Enum_columns_are_text_and_each_refuses_a_value_outside_its_list()
    {
        Assert.That(
            await PostgresFixture.Scalar(
                pg.Owner,
                "SELECT count(*) FROM pg_type t JOIN pg_namespace n ON n.oid=t.typnamespace WHERE n.nspname='public' AND t.typtype='e'"
            ),
            Is.EqualTo(0L)
        );
        Assert.That(
            await PostgresFixture.Scalar(
                pg.Owner,
                "SELECT count(*) FROM pg_constraint WHERE connamespace='public'::regnamespace AND contype='c' AND conname LIKE '%\\_known'"
            ),
            Is.EqualTo(23L)
        );
        var w = World();
        await w.Published();
        await w.Practical(true);

        var refused = Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(pg.Owner, "UPDATE practical_record_response SET response='Confirmed'")
        );

        Assert.That(refused!.SqlState, Is.EqualTo(PostgresErrorCodes.CheckViolation));
        Assert.That(refused.ConstraintName, Is.EqualTo("practical_record_response_response_known"));
    }

    [Test]
    public async Task Real_database_practical_and_theory_credit_are_derived_from_confirmed_current_facts()
    {
        var w = World();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var progress = await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default);
        Assert.That(progress.PracticalMinutes, Is.EqualTo(60));
        Assert.That(progress.TheoryMinutes, Is.EqualTo(60));
        Assert.That(progress.Percent, Is.EqualTo(100));
        await using var db = pg.OwnerDb();
        Assert.That(await db.Set<PracticalRecordResponse>().CountAsync(x => x.SchoolId == w.School), Is.EqualTo(2));
    }

    [Test]
    public async Task PostgreSQL_concurrent_identical_commands_keep_one_result_and_one_outbox_intent_set()
    {
        var w = World();
        var key = Guid.NewGuid();
        var request = new CreateProgramCommand(w.School, "B", "Concurrent");
        var results = await Task.WhenAll(
            Enumerable.Range(0, 6).Select(_ => w.Programs.CreateProgramAsync(request, key, w.Admin, default))
        );
        Assert.That(results.Select(x => x.Value.ProgramId).Distinct().Count(), Is.EqualTo(1));
        Assert.That(results.Count(x => !x.Replayed), Is.EqualTo(1));
        await using var db = pg.OwnerDb();
        Assert.That(await db.Set<LearningOperation>().CountAsync(x => x.SchoolId == w.School), Is.EqualTo(1));
    }

    [Test]
    public async Task PostgreSQL_races_between_signers_preserve_one_current_CAS_revision()
    {
        var w = World();
        await w.Published();
        var record = await w.Practical();
        async Task<bool> Sign(LearningActor actor)
        {
            try
            {
                await w.PracticalConfirmations.RespondAsync(
                    w.School,
                    record.RecordId,
                    record.Revision,
                    ResponseKind.Confirm,
                    null,
                    Guid.NewGuid(),
                    actor,
                    default
                );
                return true;
            }
            catch (ConflictException)
            {
                return false;
            }
        }
        var results = await Task.WhenAll(Sign(w.Instructor), Sign(w.Learner));
        Assert.That(results.Count(x => x), Is.EqualTo(1));
        Assert.That(
            (await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Learner, default)).PracticalMinutes,
            Is.Zero
        );
    }

    [Test]
    public async Task Runtime_cannot_rewrite_published_curriculum_facts_or_terminal_invalidation()
    {
        var w = World();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        async Task Scoped(string sql)
        {
            await PostgresFixture.Sql(
                pg.Runtime,
                $"BEGIN;SELECT set_config('vairas.school_id','{w.School}',true);{sql};COMMIT"
            );
        }

        Assert.ThrowsAsync<PostgresException>(async () =>
            await Scoped(
                $"UPDATE training_program_version SET required_practical_minutes=0 WHERE id='{w.ProgramVersion}'"
            )
        );
        Assert.ThrowsAsync<PostgresException>(async () =>
            await Scoped($"UPDATE practical_record_version SET training_minutes=1 WHERE school_id='{w.School}'")
        );
        w.Sources[w.PracticalLesson] = w.Sources[w.PracticalLesson] with
        {
            LessonRevision = 2,
            ActualEnd = w.Sources[w.PracticalLesson].ActualEnd!.Value.AddMinutes(-1),
        };
        await w.Readiness.ProgressAsync(w.School, w.Enrollment, w.Admin, default);
        Assert.ThrowsAsync<PostgresException>(async () =>
            await Scoped(
                $"UPDATE readiness_decision SET invalidated_at=NULL,invalidated_by=NULL,invalidation_reason=NULL,invalidation_dependency_revision=NULL,invalidation_scope=NULL,invalidation_effective_at=NULL WHERE id='{approval.DecisionId}'"
            )
        );
    }

    [Test]
    public async Task A_change_that_touches_no_confirmed_fact_keeps_the_approval_under_the_runtime_role()
    {
        // AC-067 on the real database: the carry-forward updates readiness_evaluation, which the runtime role must be allowed to do
        // for that one column and nothing else.
        var w = World();
        await w.Published();
        await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        var lesson = Guid.NewGuid();
        w.Sources[lesson] = new(
            lesson,
            w.School,
            1,
            TrainingKind.Practical,
            true,
            true,
            w.Clock.Now.AddHours(-9),
            w.Clock.Now.AddHours(-8),
            null,
            w.Teacher,
            w.Enrollment,
            w.Student,
            w.Vehicle,
            null
        );
        var source = await w.LessonSources.VerifySourceAsync(w.School, lesson, w.Instructor, default);
        await w.PracticalJournal.PracticalAsync(
            null,
            new(w.School, w.Enrollment, lesson, w.ProgramVersion, source.SourceSnapshotId, 60, 12, [w.Topic]),
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        var standing = (await w.Readiness.ReadinessAsync(w.School, w.Enrollment, w.Admin, default)).Single(x =>
            x.DecisionId == approval.DecisionId
        );
        Assert.That(standing.Status, Is.EqualTo("Approved"));
        Assert.That(
            await PostgresFixture.Scalar(
                pg.Owner,
                $"SELECT invalidated_at FROM readiness_decision WHERE id='{approval.DecisionId}'"
            ),
            Is.EqualTo(DBNull.Value).Or.Null
        );
        async Task Scoped(string sql)
        {
            await PostgresFixture.Sql(
                pg.Runtime,
                $"BEGIN;SELECT set_config('vairas.school_id','{w.School}',true);{sql};COMMIT"
            );
        }

        Assert.ThrowsAsync<PostgresException>(async () =>
            await Scoped($"UPDATE readiness_evaluation SET formal_status='Satisfied' WHERE school_id='{w.School}'")
        );
    }

    [Test]
    public async Task Ready_evidence_requires_relational_checks_and_release_is_revalidated()
    {
        var w = World();
        await w.Published();
        await w.Practical(true);
        var snapshot = (
            await w.Evidence.PrepareEvidenceAsync(
                w.School,
                w.Enrollment,
                new(EvidenceKind.Journal),
                Guid.NewGuid(),
                w.Admin,
                default
            )
        ).Value;
        Assert.That(snapshot.Status, Is.EqualTo(EvidenceStatus.Ready));
        await using var db = pg.OwnerDb();
        Assert.That(
            await db.Set<TrainingEvidenceCheck>().CountAsync(x => x.SnapshotId == snapshot.SnapshotId),
            Is.GreaterThan(5)
        );
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(
                pg.Runtime,
                $"BEGIN;SELECT set_config('vairas.school_id','{w.School}',true);INSERT INTO training_evidence_snapshot(id,school_id,enrollment_id,program_version_id,kind,status,checklist_version_id,dependency_revision,prepared_by,prepared_at,source_verified_at) VALUES('{Guid.NewGuid()}','{w.School}','{w.Enrollment}','{w.ProgramVersion}','Journal','Ready','{w.ChecklistId}',1,'{w.AdminUser}',clock_timestamp(),clock_timestamp());COMMIT"
            )
        );
    }

    [Test]
    public async Task Inbox_and_source_change_commit_together_and_replay_does_not_duplicate_audit()
    {
        var w = World();
        await w.Published();
        var message = new IntegrationMessage(
            Guid.NewGuid(),
            "LessonCompleted",
            1,
            "scheduling",
            w.School,
            w.PracticalLesson,
            1,
            w.Clock.Now,
            "synthetic-event",
            "{}"
        );
        await w.Events.ConsumeAsync(message, default);
        await w.Events.ConsumeAsync(message, default);
        await using var db = pg.OwnerDb();
        Assert.That(await db.Set<InboxMessage>().CountAsync(x => x.Id == message.EventId), Is.EqualTo(1));
        Assert.That(await db.Set<LessonSourceSnapshot>().CountAsync(x => x.SchoolId == w.School), Is.EqualTo(1));
    }

    [Test]
    public async Task Outbox_lease_is_exclusive_and_stale_ack_cannot_claim_delivery()
    {
        var w = World();
        await w.Published();
        await w.Practical(true);
        await PostgresFixture.Sql(
            pg.Owner,
            $"UPDATE outbox_message SET sent_at=clock_timestamp() WHERE school_id<>'{w.School}'"
        );
        await PostgresFixture.Sql(
            pg.Owner,
            $"UPDATE outbox_message SET next_attempt_at=clock_timestamp()-interval '1 second' WHERE school_id='{w.School}'"
        );
        var sender = new OutboxDeliveryRepository(pg.Delivery);
        var first = await sender.ClaimAsync(default);
        Assert.That(first, Is.Not.Null);
        await sender.FinishAsync(first!.Id, Guid.NewGuid(), true, default);
        await using (var db = pg.OwnerDb())
        {
            Assert.That((await db.Set<OutboxMessage>().SingleAsync(x => x.Id == first.Id)).SentAt, Is.Null);
        }

        await sender.FinishAsync(first.Id, first.LeaseId!.Value, true, default);
        await using (var db = pg.OwnerDb())
        {
            Assert.That((await db.Set<OutboxMessage>().SingleAsync(x => x.Id == first.Id)).SentAt, Is.Not.Null);
        }
    }
}
