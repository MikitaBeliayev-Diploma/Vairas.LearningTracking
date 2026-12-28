namespace Vairas.LearningTracking.Business.Tests.Infrastructure;

/// <summary>
/// One school with two learners, a teacher and a programme, and the services under test. The neighbouring services
/// are Moq doubles that answer from the fields of this class, so a test changes an answer by changing a field.
/// </summary>
public sealed class TestWorld
{
    public readonly Guid School = Guid.NewGuid(),
        Enrollment = Guid.NewGuid(),
        Student = Guid.NewGuid(),
        Teacher = Guid.NewGuid(),
        Group = Guid.NewGuid(),
        Branch = Guid.NewGuid(),
        Vehicle = Guid.NewGuid();
    public readonly Guid AdminUser = Guid.NewGuid(),
        TeacherUser = Guid.NewGuid(),
        StudentUser = Guid.NewGuid(),
        ChecklistId = Guid.NewGuid(),
        PracticalLesson = Guid.NewGuid(),
        TheoryLesson = Guid.NewGuid();
    public readonly Guid Topic = Guid.NewGuid(),
        FinalDefinition = Guid.NewGuid(),
        MidtermDefinition = Guid.NewGuid();

    /// <summary>A second learner of the same school with an enrollment, group and lessons of their own.</summary>
    public readonly Guid PeerEnrollment = Guid.NewGuid(),
        PeerStudent = Guid.NewGuid(),
        PeerStudentUser = Guid.NewGuid(),
        PeerGroup = Guid.NewGuid(),
        PeerPracticalLesson = Guid.NewGuid(),
        PeerTheoryLesson = Guid.NewGuid();
    public long PeerEnrollmentRevision = 1;
    public Guid Program,
        ProgramVersion;
    public bool PolicyAvailable = true,
        SourceAvailable = true,
        AuthorityAvailable = true,
        ApproverAuthorityAvailable = true,
        GrantAssessor = true,
        AssociationAvailable = true,
        AssignedToGroup = true;
    public long EnrollmentRevision = 1,
        SchoolRevision = 1;
    public string EnrollmentStatus = "Active";
    public readonly TestClock Clock = new();
    public readonly TestDatabase Memory = new();

    /// <summary>Registers a real data layer instead of the rows in memory. Set by the tests that run on PostgreSQL.</summary>
    public Action<IServiceCollection>? Persistence { get; init; }
    private readonly Mock<ILearningOwners> owners = new(MockBehavior.Strict);
    private readonly Mock<IChecklistRegistry> checklists = new(MockBehavior.Strict);
    private ServiceProvider? provider;
    public Dictionary<Guid, TrainingSource> Sources { get; } = [];
    public GroupRoster? RosterOverride;
    public Allocation[] Allocated = [];

    public TestWorld(Guid? student = null, Guid? studentUser = null)
    {
        if (student is Guid person)
        {
            Student = person;
        }

        if (studentUser is Guid user)
        {
            StudentUser = user;
        }

        SetUpOwners();
        Sources[PracticalLesson] = new(
            PracticalLesson,
            School,
            1,
            TrainingKind.Practical,
            true,
            true,
            Clock.Now.AddHours(-2),
            Clock.Now.AddHours(-1),
            null,
            Teacher,
            Enrollment,
            Student,
            Vehicle,
            null
        );
        Sources[TheoryLesson] = new(
            TheoryLesson,
            School,
            1,
            TrainingKind.Theory,
            true,
            true,
            Clock.Now.AddHours(-3),
            Clock.Now.AddHours(-2),
            1,
            Teacher,
            null,
            null,
            null,
            Group
        );
        Sources[PeerPracticalLesson] = new(
            PeerPracticalLesson,
            School,
            1,
            TrainingKind.Practical,
            true,
            true,
            Clock.Now.AddHours(-5),
            Clock.Now.AddHours(-4),
            null,
            Teacher,
            PeerEnrollment,
            PeerStudent,
            Vehicle,
            null
        );
        Sources[PeerTheoryLesson] = new(
            PeerTheoryLesson,
            School,
            1,
            TrainingKind.Theory,
            true,
            true,
            Clock.Now.AddHours(-7),
            Clock.Now.AddHours(-6),
            1,
            Teacher,
            null,
            null,
            null,
            PeerGroup
        );
    }

    public ITrainingProgramService Programs => Resolve<ITrainingProgramService>();
    public IProgramVersionService ProgramVersions => Resolve<IProgramVersionService>();
    public ITrainingEnrollmentService Enrollments => Resolve<ITrainingEnrollmentService>();
    public IPracticalJournalService PracticalJournal => Resolve<IPracticalJournalService>();
    public IPracticalConfirmationService PracticalConfirmations => Resolve<IPracticalConfirmationService>();
    public ITheoryJournalService TheoryJournal => Resolve<ITheoryJournalService>();
    public ITheoryConfirmationService TheoryConfirmations => Resolve<ITheoryConfirmationService>();
    public IReadinessService Readiness => Resolve<IReadinessService>();
    public IReadinessDecisionService ReadinessDecisions => Resolve<IReadinessDecisionService>();
    public IAssessmentService Assessments => Resolve<IAssessmentService>();
    public IAssessmentCorrectionService AssessmentCorrections => Resolve<IAssessmentCorrectionService>();
    public ITrainingEvidenceService Evidence => Resolve<ITrainingEvidenceService>();
    public IDocumentEvidenceService Documents => Resolve<IDocumentEvidenceService>();
    public IDocumentReleaseService DocumentReleases => Resolve<IDocumentReleaseService>();
    public IPlanningService Planning => Resolve<IPlanningService>();
    public IPlanningEvidenceService PlanningEvidence => Resolve<IPlanningEvidenceService>();
    public IIntegrationEventService Events => Resolve<IIntegrationEventService>();
    public ILessonSourceService LessonSources => Resolve<ILessonSourceService>();

    /// <summary>Every call gets services of its own scope, as every request does.</summary>
    public T Resolve<T>()
        where T : notnull
    {
        return Scope().ServiceProvider.GetRequiredService<T>();
    }

    public AsyncServiceScope Scope()
    {
        provider ??= BuildProvider();
        return provider.CreateAsyncScope();
    }

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddBusiness();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton(owners.Object);
        services.AddSingleton(checklists.Object);
        if (Persistence is null)
        {
            Memory.Register(services);
        }
        else
        {
            Persistence(services);
        }

        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
        );
    }

    private void SetUpOwners()
    {
        owners
            .Setup(x =>
                x.AuthorityAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<bool>()
                )
            )
            .Returns(AuthorityAsync);
        owners
            .Setup(x =>
                x.ApproverAuthorityAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid school, Guid actor, Guid enrollment, CancellationToken ct) =>
                    ApproverAuthorityAvailable
                        ? AuthorityAsync(school, actor, enrollment, null, null, ct)
                        : throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable)
            );
        owners
            .Setup(x => x.SourceAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(SourceAsync);
        owners
            .Setup(x =>
                x.RosterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<long>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(RosterAsync);
        owners
            .Setup(x =>
                x.ResourcesAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(ResourcesAsync);
        owners
            .Setup(x =>
                x.AllocationsAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid[]>(),
                    It.IsAny<Guid[]>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(AllocationsAsync);
        owners
            .Setup(x => x.AppointmentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(AppointmentAsync);
        checklists
            .Setup(x =>
                x.Find(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateOnly>())
            )
            .Returns(Find);
    }

    public LearningActor Admin =>
        new(Guid.NewGuid(), AdminUser, null, null, Clock.Now.AddSeconds(30), Guid.NewGuid().ToString("D"));
    public LearningActor Instructor =>
        new(Guid.NewGuid(), TeacherUser, null, Teacher, Clock.Now.AddSeconds(30), Guid.NewGuid().ToString("D"));
    public LearningActor Learner =>
        new(Guid.NewGuid(), StudentUser, Student, null, Clock.Now.AddSeconds(30), Guid.NewGuid().ToString("D"));
    public LearningActor Peer =>
        new(Guid.NewGuid(), PeerStudentUser, PeerStudent, null, Clock.Now.AddSeconds(30), Guid.NewGuid().ToString("D"));
    public ChecklistPolicy Policy =>
        new(
            ChecklistId,
            School,
            "B",
            "synthetic",
            "https://synthetic.invalid/checklist",
            "test-only",
            AdminUser,
            new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero),
            new(2026, 1, 1),
            new(2027, 1, 1),
            true,
            ["Identity", "ActualInterval", "TeachingMinutes", "Distance", "Topics"],
            ["Programme", "Sources", "ConfirmedPracticalRecords", "ConfirmedTheoryAttendance", "NoPendingReviews"]
        );

    public ChecklistPolicy? Find(Guid version, Guid school, string category, string pathway, DateOnly date)
    {
        return
            PolicyAvailable && version == ChecklistId && school == School && category == "B" && pathway == "synthetic"
            ? Policy
            : null;
    }

    public Task<LearningAuthority> AuthorityAsync(
        Guid school,
        Guid actor,
        Guid? enrollment,
        Guid? teacher,
        Guid? group,
        CancellationToken ct,
        bool lessonInstructor = false
    )
    {
        if (!AuthorityAvailable)
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }

        var peer = enrollment == PeerEnrollment;
        if (school != School || enrollment is not null && enrollment != Enrollment && !peer)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }
        // Each learner may act only on their own enrollment; staff and the system actor are not bound to one.
        // As in School: a teacher is admitted by the Assessor grant, by the group assignment, or as the instructor of a lesson of this learner.
        var allowed =
            actor == Guid.Empty
            || actor == AdminUser
            || actor == TeacherUser && (enrollment is null || GrantAssessor || AssignedToGroup || lessonInstructor)
            || (peer ? actor == PeerStudentUser : actor == StudentUser);
        return Task.FromResult(
            new LearningAuthority(
                school,
                actor,
                enrollment,
                enrollment is null ? null
                    : peer ? PeerStudent
                    : Student,
                enrollment is null && group is null ? "" : "B",
                enrollment is null ? ""
                    : peer ? "Active"
                    : EnrollmentStatus,
                SchoolRevision,
                enrollment is null ? 0
                    : peer ? PeerEnrollmentRevision
                    : EnrollmentRevision,
                allowed,
                actor == AdminUser,
                actor == TeacherUser,
                actor == TeacherUser && GrantAssessor,
                actor == StudentUser || actor == PeerStudentUser,
                actor == TeacherUser && AssignedToGroup,
                group
                    ?? (
                        enrollment is null ? null
                        : peer ? PeerGroup
                        : Group
                    ),
                enrollment is null || !AssociationAvailable ? null : ProgramVersion,
                group is null && enrollment is null ? null : Branch,
                Clock.Now.AddSeconds(30),
                "synthetic current School authority"
            )
        );
    }

    public Task<TrainingSource> SourceAsync(Guid school, Guid lesson, CancellationToken ct)
    {
        return !SourceAvailable ? throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable)
            : school == School && Sources.TryGetValue(lesson, out var source) ? Task.FromResult(source)
            : throw new NotFoundException(FailureReasons.NotFound);
    }

    public Task<GroupRoster> RosterAsync(
        Guid school,
        Guid group,
        long revision,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct
    )
    {
        return Task.FromResult(
            RosterOverride
                ?? (
                    group == PeerGroup
                        ? new GroupRoster(PeerGroup, School, 1, [new(PeerEnrollment, PeerStudent)])
                        : new GroupRoster(Group, School, 1, [new(Enrollment, Student)])
                )
        );
    }

    public Task<PlanningResources> ResourcesAsync(
        Guid school,
        Guid actor,
        Guid? enrollment,
        Guid? group,
        Guid teacher,
        CancellationToken ct
    )
    {
        return Task.FromResult(
            new PlanningResources(School, "B", Branch, [Teacher], [new(Enrollment, Student)], Clock.Now.AddSeconds(30))
        );
    }

    public Task<Allocations> AllocationsAsync(Guid school, Guid[] enrollments, Guid[] groups, CancellationToken ct)
    {
        return Task.FromResult(new Allocations(School, 1, Allocated));
    }

    public Task<AssessmentAppointment> AppointmentAsync(Guid school, Guid appointment, CancellationToken ct)
    {
        return Task.FromResult(
            new AssessmentAppointment(
                School,
                Enrollment,
                FinalDefinition,
                Teacher,
                "Scheduled",
                Clock.Now.AddMinutes(-5),
                Clock.Now.AddMinutes(5)
            )
        );
    }

    public SaveProgramVersionCommand Curriculum(long revision = 1, int theory = 60, int practical = 60)
    {
        return new(
            School,
            revision,
            "synthetic",
            theory,
            practical,
            60,
            60,
            new(2026, 1, 1),
            new(2027, 1, 1),
            ChecklistId,
            [new(Topic, "topic-1", "Synthetic topic")],
            [
                new(
                    Guid.NewGuid(),
                    MidtermDefinition,
                    "midterm",
                    "Synthetic midterm",
                    TrainingKind.Theory,
                    AssessmentStage.Midterm,
                    0,
                    10,
                    7,
                    false,
                    [Topic],
                    []
                ),
                new(
                    Guid.NewGuid(),
                    FinalDefinition,
                    "final",
                    "Synthetic final",
                    TrainingKind.Practical,
                    AssessmentStage.Final,
                    0,
                    10,
                    7,
                    true,
                    [Topic],
                    [
                        new(Guid.NewGuid(), "practical", RequirementKind.MinimumPracticalMinutes, practical),
                        new(Guid.NewGuid(), "theory", RequirementKind.MinimumTheoryMinutes, theory),
                    ]
                ),
            ],
            [
                new(
                    Guid.NewGuid(),
                    "synthetic-rule",
                    "https://synthetic.invalid/rule",
                    "test-only",
                    "synthetic tests only",
                    new(2026, 1, 1),
                    new(2027, 1, 1),
                    "minutes",
                    true
                ),
            ],
            [new(TrainingKind.Theory, 60, true, 15), new(TrainingKind.Practical, 60, true, 15)]
        );
    }

    public async Task Published(int theory = 60, int practical = 60)
    {
        var program = await Programs.CreateProgramAsync(
            new(School, "B", "Synthetic programme"),
            Guid.NewGuid(),
            Admin,
            default
        );
        Program = program.Value.ProgramId;
        var version = await ProgramVersions.SaveVersionAsync(
            Program,
            null,
            Curriculum(program.Value.Revision, theory, practical),
            Guid.NewGuid(),
            Admin,
            default
        );
        ProgramVersion = version.Value.ProgramVersionId;
        await ProgramVersions.LifecycleAsync(
            School,
            ProgramVersion,
            "publish",
            new(version.Value.Revision),
            Guid.NewGuid(),
            Admin,
            default
        );
        await Enrollments.StartAsync(new(School, Enrollment, ProgramVersion), Guid.NewGuid(), Admin, default);
    }

    public async Task<PracticalRecordDto> Practical(bool confirmed = false)
    {
        var source = await LessonSources.VerifySourceAsync(School, PracticalLesson, Instructor, default);
        var record = (
            await PracticalJournal.PracticalAsync(
                null,
                new(School, Enrollment, PracticalLesson, ProgramVersion, source.SourceSnapshotId, 60, 12, [Topic]),
                Guid.NewGuid(),
                Instructor,
                default
            )
        ).Value;
        if (!confirmed)
        {
            return record;
        }

        record = (
            await PracticalConfirmations.RespondAsync(
                School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                Instructor,
                default
            )
        ).Value;
        return (
            await PracticalConfirmations.RespondAsync(
                School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                Learner,
                default
            )
        ).Value;
    }

    public async Task<TheoryRecordDto> Theory(bool confirmed = false, Attendance attendance = Attendance.Present)
    {
        var source = await LessonSources.VerifySourceAsync(School, TheoryLesson, Instructor, default);
        var record = (
            await TheoryJournal.TheoryAsync(
                null,
                new(School, TheoryLesson, source.SourceSnapshotId, 60, [new(Enrollment, Student, attendance)]),
                Guid.NewGuid(),
                Instructor,
                default
            )
        ).Value;
        return confirmed
            ? (
                await TheoryConfirmations.ConfirmTheoryAsync(
                    School,
                    record.RecordId,
                    record.Revision,
                    Guid.NewGuid(),
                    Instructor,
                    default
                )
            ).Value
            : record;
    }

    /// <summary>Takes the second learner through programme start, confirmed practical and theory evidence, and an approved readiness decision.</summary>
    public async Task ApprovedPeer()
    {
        await Events.ConsumeAsync(
            new(
                Guid.NewGuid(),
                "StudentEnrollmentStarted",
                1,
                "school",
                School,
                PeerEnrollment,
                1,
                Clock.Now,
                "enrollment-2",
                "{}"
            ),
            default
        );
        await Enrollments.StartAsync(new(School, PeerEnrollment, ProgramVersion), Guid.NewGuid(), Admin, default);
        var practical = await LessonSources.VerifySourceAsync(School, PeerPracticalLesson, Instructor, default);
        var record = (
            await PracticalJournal.PracticalAsync(
                null,
                new(
                    School,
                    PeerEnrollment,
                    PeerPracticalLesson,
                    ProgramVersion,
                    practical.SourceSnapshotId,
                    60,
                    12,
                    [Topic]
                ),
                Guid.NewGuid(),
                Instructor,
                default
            )
        ).Value;
        record = (
            await PracticalConfirmations.RespondAsync(
                School,
                record.RecordId,
                record.Revision,
                ResponseKind.Confirm,
                null,
                Guid.NewGuid(),
                Instructor,
                default
            )
        ).Value;
        await PracticalConfirmations.RespondAsync(
            School,
            record.RecordId,
            record.Revision,
            ResponseKind.Confirm,
            null,
            Guid.NewGuid(),
            Peer,
            default
        );
        var theory = await LessonSources.VerifySourceAsync(School, PeerTheoryLesson, Instructor, default);
        var attendance = (
            await TheoryJournal.TheoryAsync(
                null,
                new(
                    School,
                    PeerTheoryLesson,
                    theory.SourceSnapshotId,
                    60,
                    [new(PeerEnrollment, PeerStudent, Attendance.Present)]
                ),
                Guid.NewGuid(),
                Instructor,
                default
            )
        ).Value;
        await TheoryConfirmations.ConfirmTheoryAsync(
            School,
            attendance.RecordId,
            attendance.Revision,
            Guid.NewGuid(),
            Instructor,
            default
        );
        var evaluation = (
            await Readiness.EvaluateAsync(School, PeerEnrollment, new(FinalDefinition), Guid.NewGuid(), Peer, default)
        ).Value;
        await ReadinessDecisions.DecideAsync(
            School,
            PeerEnrollment,
            new(evaluation.EvaluationId, Decision.Approved, "Observed synthetic competence", evaluation.Revision),
            Guid.NewGuid(),
            Instructor,
            default
        );
    }

    /// <summary>What Document Management asks for when a completion report is published, or used once it is.</summary>
    public async Task<DocumentReleaseDto> DecideReport(TrainingEvidenceDto report, string purpose = "Publication")
    {
        return await DocumentReleases.DecideDocumentAsync(
            Guid.NewGuid(),
            new(
                School,
                Enrollment,
                report.SnapshotId,
                report.DependencyRevision,
                Guid.NewGuid(),
                AdminUser,
                "CompletionReport",
                new string('a', 64),
                purpose
            ),
            default
        );
    }

    public async Task<ReadinessDto> Approved()
    {
        var evaluation = (
            await Readiness.EvaluateAsync(School, Enrollment, new(FinalDefinition), Guid.NewGuid(), Learner, default)
        ).Value;
        return (
            await ReadinessDecisions.DecideAsync(
                School,
                Enrollment,
                new(evaluation.EvaluationId, Decision.Approved, "Observed synthetic competence", evaluation.Revision),
                Guid.NewGuid(),
                Instructor,
                default
            )
        ).Value;
    }
}
