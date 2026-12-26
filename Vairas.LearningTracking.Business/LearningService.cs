using System.Security.Cryptography;
using System.Text;
using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Business;

public sealed partial class LearningService(
    ILearningStore store,
    ILearningOwners owners,
    IChecklistRegistry policies,
    TimeProvider clock
) : ILearningService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>The system clock can step back. A later fact is never recorded earlier than the fact it follows.</summary>
    private static DateTimeOffset NotBefore(DateTimeOffset now, DateTimeOffset? floor) =>
        floor is { } f && now < f ? f : now;

    private DateOnly Today =>
        DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(Now, TimeZoneInfo.FindSystemTimeZoneById("Europe/Vilnius")).DateTime
        );

    private static void Id(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }
    }

    private static void Text(string? value, int max = 1000)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }
    }

    private void Admission(LearningActor actor)
    {
        Id(actor.UserId);
        if (actor.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AdmissionExpired);
        }
    }

    private async Task<LearningAuthority> Authority(
        Guid school,
        LearningActor actor,
        Guid? enrollment,
        CancellationToken ct,
        Guid? teacher = null,
        Guid? group = null,
        bool instructsLesson = false
    )
    {
        Id(school);
        Admission(actor);
        // AC-028/059/075: the instructor of one of this learner's lessons is connected to the enrollment by that lesson.
        var instructs = instructsLesson;
        if (
            !instructs
            && enrollment is Guid learner
            && actor.TeacherId is Guid own
            && (teacher is null || teacher == own)
        )
        {
            await using var sources = await store.OpenAsync(school, false, ct);
            // Only the latest valid state of each lesson counts: an instructor replaced on the lesson, or a lesson whose
            // source is no longer valid, does not keep the connection (AC-061).
            instructs = (await sources.ListAsync<LessonSourceSnapshot>(x => x.EnrollmentId == learner, ct))
                .GroupBy(x => x.LessonId)
                .Select(g => g.OrderByDescending(x => x.LessonRevision).ThenByDescending(x => x.CapturedAt).First())
                .Any(x => x.InstructorId == own && x.SourceValid);
        }
        var a = await owners.AuthorityAsync(
            school,
            actor.UserId,
            enrollment,
            teacher ?? actor.TeacherId,
            group,
            ct,
            instructs
        );
        if (
            a.SchoolId != school
            || a.ActorUserId != actor.UserId
            || a.EnrollmentId != enrollment
            || a.SchoolRevision < 1
            || a.ValidUntil <= Now
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidSchoolEvidence);
        }

        if (!a.Allowed)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        Admission(actor);
        return a;
    }

    /// <summary>
    /// AC-061: the Assessor grant admits a teacher to an enrollment for the readiness decision and the assessment result.
    /// It does not open the learner's journal: individual records are read by the administrator, the learner and the
    /// teacher assigned to the learner's group. Anyone else is answered as if the enrollment did not exist.
    /// </summary>
    private static void JournalReader(LearningAuthority a)
    {
        if (!WholeJournal(a) && !a.Teacher)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }
    }

    private static bool WholeJournal(LearningAuthority a) => a.Administrator || a.Self || a.AssignedTeacher;

    /// <summary>A teacher who is not assigned to the learner's group still reads the records of the lessons that teacher gave.</summary>
    private static async Task<bool> OwnLesson(
        ILearningSession s,
        PracticalTrainingRecord record,
        LearningActor actor,
        CancellationToken ct
    )
    {
        if (actor.TeacherId is not Guid teacher || record.CurrentVersionId is not Guid current)
        {
            return false;
        }

        var version = await Required<PracticalRecordVersion>(s, current, ct);
        return (await Required<LessonSourceSnapshot>(s, version.SourceSnapshotId, ct)).InstructorId == teacher;
    }

    private static void Admin(LearningAuthority a)
    {
        if (!a.Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
    }

    private static void Active(LearningAuthority a)
    {
        if (a.EnrollmentId is not null && a.EnrollmentStatus != "Active")
        {
            throw new UnprocessableEntityException(FailureReasons.EnrollmentNotActive);
        }
    }

    private static void Assessor(LearningAuthority a)
    {
        if (!a.Teacher || !a.Assessor)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        Active(a);
    }

    private static void Teacher(LearningActor actor, LearningAuthority a, LessonSourceSnapshot source)
    {
        if (!a.Teacher || actor.TeacherId != source.InstructorId)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        Active(a);
    }

    private static async Task<T> Required<T>(ILearningSession s, Guid id, CancellationToken ct)
        where T : class, ISchoolRow =>
        await s.FindAsync<T>(x => x.Id == id, ct) ?? throw new NotFoundException(FailureReasons.NotFound);

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string Fingerprint<T>(string command, Guid? target, T payload, LearningActor actor) =>
        Hash(
            Wire.Save(
                new
                {
                    command,
                    target,
                    actor.UserId,
                    actor.Channel,
                    payload,
                }
            )
        );

    private async Task<CommandResult<TResult>> Command<TRequest, TResult>(
        Guid school,
        Guid operation,
        string command,
        Guid? target,
        TRequest payload,
        LearningActor actor,
        LearningAuthority authority,
        Func<ILearningSession, Task<TResult>> apply,
        CancellationToken ct
    )
    {
        Id(operation);
        Admission(actor);
        if (authority.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AuthorityExpired);
        }

        var fingerprint = Fingerprint(command, target, payload, actor);
        await using var s = await store.OpenAsync(school, true, ct);
        Admission(actor);
        if (authority.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AuthorityExpired);
        }

        var prior = await s.FindAsync<LearningOperation>(x => x.Id == operation, ct);
        if (prior is not null)
        {
            if (prior.ActorId != actor.UserId || prior.Fingerprint != fingerprint)
            {
                throw new ConflictException(FailureReasons.IdempotencyKeyReused);
            }

            return new(Wire.Read<TResult>(prior.ResultJson), true);
        }
        await ObserveAuthority(s, school, authority, actor, ct);
        var result = await apply(s);
        s.Add(
            new LearningOperation
            {
                Id = operation,
                SchoolId = school,
                ActorId = actor.UserId,
                Fingerprint = fingerprint,
                Command = command,
                ResultJson = Wire.Save(result),
                ResultId = target ?? Guid.Empty,
                AppliedAt = Now,
            }
        );
        Audit(s, school, actor, command, target ?? operation, operation);
        await s.CommitAsync(ct);
        return new(result, false);
    }

    private void Audit(
        ILearningSession s,
        Guid school,
        LearningActor actor,
        string action,
        Guid target,
        Guid? operation = null,
        string? reason = null,
        Guid? source = null,
        long? dependency = null
    )
    {
        s.Add(
            new LearningAuditEvent
            {
                Id = Guid.NewGuid(),
                SchoolId = school,
                ActorId = actor.UserId,
                OccurredAt = Now,
                Channel = actor.Channel,
                Action = action,
                TargetType = "Learning",
                TargetId = target,
                Outcome = "Applied",
                CorrelationId = Guid.TryParse(actor.CorrelationId, out var c) ? c : Guid.NewGuid(),
                CommandId = operation,
                Reason = reason,
                SourceSnapshotId = source,
                DependencyRevision = dependency,
            }
        );
    }

    private void Event<T>(
        ILearningSession s,
        Guid school,
        Guid aggregate,
        long revision,
        string type,
        T payload,
        LearningActor actor
    )
    {
        s.Add(
            new OutboxMessage
            {
                Id = Guid.NewGuid(),
                SchoolId = school,
                AggregateId = aggregate,
                AggregateVersion = revision,
                EventType = type,
                Payload = Wire.Save(payload),
                CorrelationId = actor.CorrelationId,
                OccurredAt = Now,
                NextAttemptAt = Now,
            }
        );
    }

    /// <summary>
    /// The confirmed practical facts readiness is calculated from: every credited record version that carries training time.
    /// A change that leaves this unchanged (a new record awaiting confirmation, a zero-minute record, the first of two
    /// confirmations) is not a material change of a prerequisite fact.
    /// </summary>
    private async Task<string> CreditedFacts(ILearningSession s, Guid enrollment, CancellationToken ct) =>
        string.Join(
            ',',
            (await Credit(s, enrollment, ct))
                .Practical.Where(x => x.Eligible && (x.Version.TrainingMinutes ?? 0) > 0)
                .Select(x => x.Version.Id)
                .Order()
        );

    private async Task Touch(
        ILearningSession s,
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
            var training = await s.FindAsync<StudentTraining>(x => x.Id == enrollment, ct);
            if (training is null)
            {
                continue;
            }

            training.DependencyRevision++;
            foreach (
                var decision in await s.ListAsync<ReadinessDecision>(
                    x => x.EnrollmentId == enrollment && x.Decision == Decision.Approved && x.InvalidatedAt == null,
                    ct
                )
            )
            {
                if (decision.Id == preserveDecision)
                {
                    continue;
                }

                if (!material)
                {
                    // AC-067: the journal changed, but no confirmed prerequisite fact did. The approval stands; its evaluation is
                    // carried to the new revision so that it is not reported as stale, and the carry is audited.
                    var evaluation = await Required<ReadinessEvaluation>(s, decision.EvaluationId, ct);
                    if (evaluation.DependencyRevision == training.DependencyRevision - 1)
                    {
                        evaluation.DependencyRevision = training.DependencyRevision;
                        Audit(
                            s,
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
                decision.InvalidatedAt = NotBefore(Now, decision.DecidedAt);
                decision.InvalidatedBy = actor.UserId;
                decision.InvalidationReason = reason;
                decision.InvalidationDependencyRevision = training.DependencyRevision;
                decision.InvalidationScope =
                    scope == InvalidationScope.ProspectiveOnly && effective < decision.DecidedAt
                        ? InvalidationScope.HistoricalReviewRequired
                        : scope;
                decision.InvalidationEffectiveAt =
                    scope == InvalidationScope.ProspectiveOnly
                        ? effective ?? NotBefore(Now, decision.DecidedAt)
                        : effective;
                Audit(
                    s,
                    school,
                    actor,
                    "ReadinessInvalidated",
                    decision.Id,
                    reason: reason,
                    dependency: training.DependencyRevision
                );
            }
            Event(
                s,
                school,
                enrollment,
                training.DependencyRevision,
                "TrainingEvidenceInvalidated",
                new
                {
                    schoolId = school,
                    enrollmentId = enrollment,
                    dependencyRevision = training.DependencyRevision,
                    reason,
                },
                actor
            );
        }
    }

    /// <summary>
    /// A command observes School authority only for the enrollment it concerns. A newer School revision by itself says
    /// nothing about other learners: an approval is withdrawn only when its own enrollment changed (AC-067, AC-081).
    /// The school-wide revision is advanced by <see cref="RevalidateSchoolAuthority"/>, which re-checks each enrollment
    /// that still holds an approval; a command never advances it, so that re-check is not skipped.
    /// </summary>
    private async Task ObserveAuthority(
        ILearningSession s,
        Guid school,
        LearningAuthority authority,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var state = await s.FindAsync<SchoolSourceState>(x => x.Id == school, ct);
        if (state is not null && authority.SchoolRevision < state.Revision)
        {
            throw new ServiceUnavailableException(FailureReasons.SchoolRevisionStale);
        }

        if (authority.EnrollmentId is Guid enrollment && authority.EnrollmentRevision > 0)
        {
            await ObserveEnrollment(s, school, enrollment, authority, actor, ct);
        }
    }

    /// <summary>Records the enrollment's School revision and status; returns after withdrawing its approvals when either changed.</summary>
    private async Task<bool> ObserveEnrollment(
        ILearningSession s,
        Guid school,
        Guid enrollment,
        LearningAuthority authority,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var source = await s.FindAsync<EnrollmentSourceState>(x => x.Id == enrollment, ct);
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
            await Touch(
                s,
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

    private async Task<(
        StudentTraining Training,
        TrainingProgram Program,
        TrainingProgramVersion Version,
        ChecklistPolicy? Policy
    )> Programme(ILearningSession s, Guid enrollment, CancellationToken ct, bool requireApplicable = true)
    {
        var training = await Required<StudentTraining>(s, enrollment, ct);
        if (training.ProgramVersionId is not Guid versionId)
        {
            throw new UnprocessableEntityException(FailureReasons.ProgrammeNotAssigned);
        }

        var version = await Required<TrainingProgramVersion>(s, versionId, ct);
        var program = await Required<TrainingProgram>(s, version.ProgramId, ct);
        var policy = Policy(program, version);
        if (policy is not null)
        {
            var attestation = await s.FindAsync<PolicyAttestation>(x => x.Id == policy.VersionId, ct);
            if (attestation?.Checksum != Hash(Wire.Save(policy)))
            {
                policy = null;
            }
        }
        if (
            requireApplicable
            && (
                version.Status == ProgramStatus.Draft
                || !version.LegalBasisVerified
                || version.EffectiveFrom > Today
                || version.EffectiveTo < Today
                || policy is null
            )
        )
        {
            throw new UnprocessableEntityException(FailureReasons.ProgrammeNotApplicable);
        }

        if (program.CategoryCode != training.CategoryCode)
        {
            throw new UnprocessableEntityException(FailureReasons.ProgrammeCategoryMismatch);
        }

        return (training, program, version, policy);
    }

    private ChecklistPolicy? Policy(TrainingProgram p, TrainingProgramVersion v) =>
        v.JournalChecklistVersionId is Guid id
            ? policies.Find(id, p.SchoolId, p.CategoryCode, v.PathwayCode, Today)
            : null;

    internal static LearningActor SystemActor(string correlation) =>
        new(
            Guid.Empty,
            Guid.Parse("c0631ba1-81c9-4ce0-9e04-840def1f0a13"),
            null,
            null,
            DateTimeOffset.MaxValue,
            correlation,
            Channel.Integration
        );
}
