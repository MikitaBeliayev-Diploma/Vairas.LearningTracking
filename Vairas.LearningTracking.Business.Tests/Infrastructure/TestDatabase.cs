namespace Vairas.LearningTracking.Business.Tests.Infrastructure;

/// <summary>
/// The database of the unit tests: rows in memory behind Moq doubles of the repositories and of the unit of work.
/// A transaction works on its own copy of the rows and sees only the rows of its school; a commit makes the copy the
/// stored state, anything else is dropped. Transactions run one at a time, as the commands of a school do.
/// </summary>
public sealed class TestDatabase
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Mock<IUnitOfWork> unitOfWork = new(MockBehavior.Strict);
    private readonly Mock<ITrainingProgramRepository> trainingProgramRepository = new(MockBehavior.Strict);
    private readonly Mock<IStudentTrainingRepository> studentTrainingRepository = new(MockBehavior.Strict);
    private readonly Mock<ISchoolStateRepository> schoolStateRepository = new(MockBehavior.Strict);
    private readonly Mock<ILessonSourceRepository> lessonSourceRepository = new(MockBehavior.Strict);
    private readonly Mock<IPracticalRecordRepository> practicalRecordRepository = new(MockBehavior.Strict);
    private readonly Mock<ITheoryRecordRepository> theoryRecordRepository = new(MockBehavior.Strict);
    private readonly Mock<IReadinessRepository> readinessRepository = new(MockBehavior.Strict);
    private readonly Mock<IAssessmentRepository> assessmentRepository = new(MockBehavior.Strict);
    private readonly Mock<ITrainingEvidenceRepository> trainingEvidenceRepository = new(MockBehavior.Strict);
    private readonly Mock<ILearningOperationRepository> learningOperationRepository = new(MockBehavior.Strict);
    private readonly Mock<IAuditEventRepository> auditEventRepository = new(MockBehavior.Strict);
    private readonly Mock<IInboxRepository> inboxRepository = new(MockBehavior.Strict);
    private readonly Mock<IOutboxRepository> outboxRepository = new(MockBehavior.Strict);

    /// <summary>The rows of the open transaction. Outside a transaction there are none.</summary>
    private List<ISchoolRow> current = [];
    private Guid school;
    private bool write;

    /// <summary>The committed rows of every school.</summary>
    public List<ISchoolRow> Rows { get; private set; } = [];

    public TestDatabase()
    {
        SetUpUnitOfWork();
        SetUpTrainingProgramRepository();
        SetUpStudentTrainingRepository();
        SetUpSchoolStateRepository();
        SetUpLessonSourceRepository();
        SetUpPracticalRecordRepository();
        SetUpTheoryRecordRepository();
        SetUpReadinessRepository();
        SetUpAssessmentRepository();
        SetUpTrainingEvidenceRepository();
        SetUpLearningOperationRepository();
        SetUpAuditEventRepository();
        SetUpInboxRepository();
        SetUpOutboxRepository();
    }

    public void Register(IServiceCollection services)
    {
        services.AddSingleton(unitOfWork.Object);
        services.AddSingleton(trainingProgramRepository.Object);
        services.AddSingleton(studentTrainingRepository.Object);
        services.AddSingleton(schoolStateRepository.Object);
        services.AddSingleton(lessonSourceRepository.Object);
        services.AddSingleton(practicalRecordRepository.Object);
        services.AddSingleton(theoryRecordRepository.Object);
        services.AddSingleton(readinessRepository.Object);
        services.AddSingleton(assessmentRepository.Object);
        services.AddSingleton(trainingEvidenceRepository.Object);
        services.AddSingleton(learningOperationRepository.Object);
        services.AddSingleton(auditEventRepository.Object);
        services.AddSingleton(inboxRepository.Object);
        services.AddSingleton(outboxRepository.Object);
    }

    private IEnumerable<T> Of<T>()
        where T : class, ISchoolRow
    {
        return current.OfType<T>().Where(x => x.SchoolId == school);
    }

    private void Add(ISchoolRow row)
    {
        Assert.That(write);
        Assert.That(row.SchoolId, Is.EqualTo(school));
        current.Add(row);
    }

    private static ISchoolRow Copy(ISchoolRow row)
    {
        return (ISchoolRow)
            JsonSerializer.Deserialize(
                JsonSerializer.Serialize(row, row.GetType(), Wire.Json),
                row.GetType(),
                Wire.Json
            )!;
    }

    private void SetUpUnitOfWork()
    {
        unitOfWork
            .Setup(x => x.BeginTransactionAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns(
                async (Guid schoolId, bool writing, CancellationToken ct) =>
                {
                    await gate.WaitAsync(ct);
                    current = Rows.Select(Copy).ToList();
                    school = schoolId;
                    write = writing;
                    var transaction = new Mock<IUnitOfWorkTransaction>(MockBehavior.Strict);
                    transaction
                        .Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
                        .Returns(() =>
                        {
                            Assert.That(write);
                            Rows = current;
                            return Task.CompletedTask;
                        });
                    transaction
                        .Setup(x => x.DisposeAsync())
                        .Returns(() =>
                        {
                            current = [];
                            gate.Release();
                            return ValueTask.CompletedTask;
                        });
                    return transaction.Object;
                }
            );
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    private void SetUpTrainingProgramRepository()
    {
        trainingProgramRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Of<TrainingProgram>().SingleOrDefault(x => x.Id == id));
        trainingProgramRepository
            .Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((CancellationToken _) => Of<TrainingProgram>().ToArray());
        trainingProgramRepository
            .Setup(x => x.ListByCategoryAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (string categoryCode, CancellationToken _) =>
                    Of<TrainingProgram>().Where(x => x.CategoryCode == categoryCode).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.FindVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<TrainingProgramVersion>().SingleOrDefault(x => x.Id == id)
            );
        trainingProgramRepository
            .Setup(x => x.ListVersionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programId, CancellationToken _) =>
                    Of<TrainingProgramVersion>().Where(x => x.ProgramId == programId).ToArray()
            );
        trainingProgramRepository
            .Setup(x =>
                x.ListPublishedVersionsAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> programIds, string pathwayCode, CancellationToken _) =>
                    Of<TrainingProgramVersion>()
                        .Where(x =>
                            programIds.Contains(x.ProgramId)
                            && x.PathwayCode == pathwayCode
                            && x.Status == ProgramStatus.Published
                        )
                        .ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListTopicsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programVersionId, CancellationToken _) =>
                    Of<TrainingTopic>().Where(x => x.ProgramVersionId == programVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListTopicsByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                    Of<TrainingTopic>().Where(x => ids.Contains(x.Id)).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.FindDefinitionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<AssessmentDefinition>().SingleOrDefault(x => x.Id == id)
            );
        trainingProgramRepository
            .Setup(x =>
                x.FindDefinitionByCodeAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                (Guid programId, string code, CancellationToken _) =>
                    Of<AssessmentDefinition>().SingleOrDefault(x => x.ProgramId == programId && x.Code == code)
            );
        trainingProgramRepository
            .Setup(x => x.ListDefinitionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programId, CancellationToken _) =>
                    Of<AssessmentDefinition>().Where(x => x.ProgramId == programId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.FindDefinitionVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<AssessmentDefinitionVersion>().SingleOrDefault(x => x.Id == id)
            );
        trainingProgramRepository
            .Setup(x => x.ListDefinitionVersionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programVersionId, CancellationToken _) =>
                    Of<AssessmentDefinitionVersion>().Where(x => x.ProgramVersionId == programVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListRequiredDefinitionVersionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programVersionId, CancellationToken _) =>
                    Of<AssessmentDefinitionVersion>()
                        .Where(x => x.ProgramVersionId == programVersionId && x.RequiredForCompletion)
                        .ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListAssessmentTopicsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programVersionId, CancellationToken _) =>
                    Of<AssessmentTopic>().Where(x => x.ProgramVersionId == programVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListAssessmentTopicsOfDefinitionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid definitionVersionId, CancellationToken _) =>
                    Of<AssessmentTopic>().Where(x => x.DefinitionVersionId == definitionVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListRequirementsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programVersionId, CancellationToken _) =>
                    Of<AdmissionRequirement>().Where(x => x.ProgramVersionId == programVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListRequirementsOfDefinitionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid definitionVersionId, CancellationToken _) =>
                    Of<AdmissionRequirement>().Where(x => x.DefinitionVersionId == definitionVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListRuleSourcesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programVersionId, CancellationToken _) =>
                    Of<ProgramRuleSource>().Where(x => x.ProgramVersionId == programVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.ListPlanningPoliciesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid programVersionId, CancellationToken _) =>
                    Of<LessonPlanningPolicy>().Where(x => x.ProgramVersionId == programVersionId).ToArray()
            );
        trainingProgramRepository
            .Setup(x => x.FindAttestationAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid checklistVersionId, CancellationToken _) =>
                    Of<PolicyAttestation>().SingleOrDefault(x => x.Id == checklistVersionId)
            );
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<TrainingProgram>()))
            .Callback((TrainingProgram row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<TrainingProgramVersion>()))
            .Callback((TrainingProgramVersion row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<TrainingTopic>()))
            .Callback((TrainingTopic row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<ProgramRuleSource>()))
            .Callback((ProgramRuleSource row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<AssessmentDefinition>()))
            .Callback((AssessmentDefinition row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<AssessmentDefinitionVersion>()))
            .Callback((AssessmentDefinitionVersion row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<AssessmentTopic>()))
            .Callback((AssessmentTopic row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<AdmissionRequirement>()))
            .Callback((AdmissionRequirement row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<LessonPlanningPolicy>()))
            .Callback((LessonPlanningPolicy row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.Add(It.IsAny<PolicyAttestation>()))
            .Callback((PolicyAttestation row) => Add(row));
        trainingProgramRepository
            .Setup(x => x.RemoveCurriculumAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid programVersionId, CancellationToken _) =>
                {
                    current.RemoveAll(x =>
                        x is AdmissionRequirement requirement && requirement.ProgramVersionId == programVersionId
                        || x is AssessmentTopic assessmentTopic && assessmentTopic.ProgramVersionId == programVersionId
                        || x is AssessmentDefinitionVersion definition
                            && definition.ProgramVersionId == programVersionId
                        || x is TrainingTopic topic && topic.ProgramVersionId == programVersionId
                        || x is ProgramRuleSource source && source.ProgramVersionId == programVersionId
                        || x is LessonPlanningPolicy policy && policy.ProgramVersionId == programVersionId
                    );
                    return Task.CompletedTask;
                }
            );
    }

    private void SetUpStudentTrainingRepository()
    {
        studentTrainingRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<StudentTraining>().SingleOrDefault(x => x.Id == enrollmentId)
            );
        studentTrainingRepository
            .Setup(x => x.Add(It.IsAny<StudentTraining>()))
            .Callback((StudentTraining row) => Add(row));
    }

    private void SetUpSchoolStateRepository()
    {
        schoolStateRepository
            .Setup(x => x.FindEnrollmentStateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<EnrollmentSourceState>().SingleOrDefault(x => x.Id == enrollmentId)
            );
        schoolStateRepository
            .Setup(x => x.FindSchoolStateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid schoolId, CancellationToken _) => Of<SchoolSourceState>().SingleOrDefault(x => x.Id == schoolId)
            );
        schoolStateRepository
            .Setup(x => x.Add(It.IsAny<EnrollmentSourceState>()))
            .Callback((EnrollmentSourceState row) => Add(row));
        schoolStateRepository
            .Setup(x => x.Add(It.IsAny<SchoolSourceState>()))
            .Callback((SchoolSourceState row) => Add(row));
    }

    private void SetUpLessonSourceRepository()
    {
        lessonSourceRepository
            .Setup(x => x.FindSnapshotAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<LessonSourceSnapshot>().SingleOrDefault(x => x.Id == id)
            );
        lessonSourceRepository
            .Setup(x => x.ListSnapshotsOfEnrollmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<LessonSourceSnapshot>().Where(x => x.EnrollmentId == enrollmentId).ToArray()
            );
        lessonSourceRepository
            .Setup(x =>
                x.ListSnapshotsOfLessonsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> lessonIds, CancellationToken _) =>
                    Of<LessonSourceSnapshot>().Where(x => lessonIds.Contains(x.LessonId)).ToArray()
            );
        lessonSourceRepository
            .Setup(x => x.FindStateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid lessonId, CancellationToken _) =>
                    Of<LessonSourceState>().SingleOrDefault(x => x.LessonId == lessonId)
            );
        lessonSourceRepository
            .Setup(x => x.ListStatesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> lessonIds, CancellationToken _) =>
                    Of<LessonSourceState>().Where(x => lessonIds.Contains(x.LessonId)).ToArray()
            );
        lessonSourceRepository
            .Setup(x => x.Add(It.IsAny<LessonSourceSnapshot>()))
            .Callback((LessonSourceSnapshot row) => Add(row));
        lessonSourceRepository
            .Setup(x => x.Add(It.IsAny<LessonSourceState>()))
            .Callback((LessonSourceState row) => Add(row));
    }

    private void SetUpPracticalRecordRepository()
    {
        practicalRecordRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<PracticalTrainingRecord>().SingleOrDefault(x => x.Id == id)
            );
        practicalRecordRepository
            .Setup(x => x.FindByLessonAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid lessonId, Guid enrollmentId, CancellationToken _) =>
                    Of<PracticalTrainingRecord>()
                        .SingleOrDefault(x => x.LessonId == lessonId && x.EnrollmentId == enrollmentId)
            );
        practicalRecordRepository
            .Setup(x => x.ListByEnrollmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<PracticalTrainingRecord>().Where(x => x.EnrollmentId == enrollmentId).ToArray()
            );
        practicalRecordRepository
            .Setup(x => x.FindVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<PracticalRecordVersion>().SingleOrDefault(x => x.Id == id)
            );
        practicalRecordRepository
            .Setup(x => x.ListVersionsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> recordIds, CancellationToken _) =>
                    Of<PracticalRecordVersion>().Where(x => recordIds.Contains(x.RecordId)).ToArray()
            );
        practicalRecordRepository
            .Setup(x => x.ListResponsesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid recordId, CancellationToken _) =>
                    Of<PracticalRecordResponse>().Where(x => x.RecordId == recordId).ToArray()
            );
        practicalRecordRepository
            .Setup(x =>
                x.ListResponsesOfRecordsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> recordIds, CancellationToken _) =>
                    Of<PracticalRecordResponse>().Where(x => recordIds.Contains(x.RecordId)).ToArray()
            );
        practicalRecordRepository
            .Setup(x => x.ListResponsesOfVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid recordVersionId, CancellationToken _) =>
                    Of<PracticalRecordResponse>().Where(x => x.RecordVersionId == recordVersionId).ToArray()
            );
        practicalRecordRepository
            .Setup(x => x.ListTopicsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid recordVersionId, CancellationToken _) =>
                    Of<PracticalRecordTopic>().Where(x => x.RecordVersionId == recordVersionId).ToArray()
            );
        practicalRecordRepository
            .Setup(x => x.Add(It.IsAny<PracticalTrainingRecord>()))
            .Callback((PracticalTrainingRecord row) => Add(row));
        practicalRecordRepository
            .Setup(x => x.Add(It.IsAny<PracticalRecordVersion>()))
            .Callback((PracticalRecordVersion row) => Add(row));
        practicalRecordRepository
            .Setup(x => x.Add(It.IsAny<PracticalRecordTopic>()))
            .Callback((PracticalRecordTopic row) => Add(row));
        practicalRecordRepository
            .Setup(x => x.Add(It.IsAny<PracticalRecordResponse>()))
            .Callback((PracticalRecordResponse row) => Add(row));
    }

    private void SetUpTheoryRecordRepository()
    {
        theoryRecordRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<TheoryTrainingRecord>().SingleOrDefault(x => x.Id == id)
            );
        theoryRecordRepository
            .Setup(x => x.FindByLessonAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid lessonId, CancellationToken _) =>
                    Of<TheoryTrainingRecord>().SingleOrDefault(x => x.LessonId == lessonId)
            );
        theoryRecordRepository
            .Setup(x => x.ListByLessonAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid lessonId, CancellationToken _) =>
                    Of<TheoryTrainingRecord>().Where(x => x.LessonId == lessonId).ToArray()
            );
        theoryRecordRepository
            .Setup(x => x.ListByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                    Of<TheoryTrainingRecord>().Where(x => ids.Contains(x.Id)).ToArray()
            );
        theoryRecordRepository
            .Setup(x => x.FindVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Of<TheoryRecordVersion>().SingleOrDefault(x => x.Id == id));
        theoryRecordRepository
            .Setup(x => x.ListVersionsByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                    Of<TheoryRecordVersion>().Where(x => ids.Contains(x.Id)).ToArray()
            );
        theoryRecordRepository
            .Setup(x =>
                x.ListVersionsOfRecordsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> recordIds, CancellationToken _) =>
                    Of<TheoryRecordVersion>().Where(x => recordIds.Contains(x.RecordId)).ToArray()
            );
        theoryRecordRepository
            .Setup(x => x.FindAttendanceAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Of<TheoryAttendance>().SingleOrDefault(x => x.Id == id));
        theoryRecordRepository
            .Setup(x => x.ListAttendanceAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid recordVersionId, CancellationToken _) =>
                    Of<TheoryAttendance>().Where(x => x.RecordVersionId == recordVersionId).ToArray()
            );
        theoryRecordRepository
            .Setup(x =>
                x.ListAttendanceOfVersionsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> recordVersionIds, CancellationToken _) =>
                    Of<TheoryAttendance>().Where(x => recordVersionIds.Contains(x.RecordVersionId)).ToArray()
            );
        theoryRecordRepository
            .Setup(x => x.ListAttendanceOfEnrollmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<TheoryAttendance>().Where(x => x.EnrollmentId == enrollmentId).ToArray()
            );
        theoryRecordRepository
            .Setup(x => x.Add(It.IsAny<TheoryTrainingRecord>()))
            .Callback((TheoryTrainingRecord row) => Add(row));
        theoryRecordRepository
            .Setup(x => x.Add(It.IsAny<TheoryRecordVersion>()))
            .Callback((TheoryRecordVersion row) => Add(row));
        theoryRecordRepository
            .Setup(x => x.Add(It.IsAny<TheoryAttendance>()))
            .Callback((TheoryAttendance row) => Add(row));
    }

    private void SetUpReadinessRepository()
    {
        readinessRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Of<AssessmentReadiness>().SingleOrDefault(x => x.Id == id));
        readinessRepository
            .Setup(x => x.FindByDefinitionAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, Guid definitionVersionId, CancellationToken _) =>
                    Of<AssessmentReadiness>()
                        .SingleOrDefault(x =>
                            x.EnrollmentId == enrollmentId && x.DefinitionVersionId == definitionVersionId
                        )
            );
        readinessRepository
            .Setup(x => x.ListByEnrollmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<AssessmentReadiness>().Where(x => x.EnrollmentId == enrollmentId).ToArray()
            );
        readinessRepository
            .Setup(x => x.FindEvaluationAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Of<ReadinessEvaluation>().SingleOrDefault(x => x.Id == id));
        readinessRepository
            .Setup(x => x.ListRequirementResultsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid evaluationId, CancellationToken _) =>
                    Of<ReadinessRequirementResult>().Where(x => x.EvaluationId == evaluationId).ToArray()
            );
        readinessRepository
            .Setup(x => x.FindDecisionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Of<ReadinessDecision>().SingleOrDefault(x => x.Id == id));
        readinessRepository
            .Setup(x => x.ListDecisionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<ReadinessDecision>().Where(x => x.EnrollmentId == enrollmentId).ToArray()
            );
        readinessRepository
            .Setup(x =>
                x.ListDecisionsOfReadinessAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> readinessIds, CancellationToken _) =>
                    Of<ReadinessDecision>().Where(x => readinessIds.Contains(x.ReadinessId)).ToArray()
            );
        readinessRepository
            .Setup(x => x.ListStandingApprovalsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<ReadinessDecision>()
                        .Where(x =>
                            x.EnrollmentId == enrollmentId && x.Decision == Decision.Approved && x.InvalidatedAt == null
                        )
                        .ToArray()
            );
        readinessRepository
            .Setup(x => x.ListStandingApprovalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (CancellationToken _) =>
                    Of<ReadinessDecision>()
                        .Where(x => x.Decision == Decision.Approved && x.InvalidatedAt == null)
                        .ToArray()
            );
        readinessRepository
            .Setup(x => x.Add(It.IsAny<AssessmentReadiness>()))
            .Callback((AssessmentReadiness row) => Add(row));
        readinessRepository
            .Setup(x => x.Add(It.IsAny<ReadinessEvaluation>()))
            .Callback((ReadinessEvaluation row) => Add(row));
        readinessRepository
            .Setup(x => x.Add(It.IsAny<ReadinessRequirementResult>()))
            .Callback((ReadinessRequirementResult row) => Add(row));
        readinessRepository
            .Setup(x => x.Add(It.IsAny<ReadinessEvidenceBasis>()))
            .Callback((ReadinessEvidenceBasis row) => Add(row));
        readinessRepository
            .Setup(x => x.Add(It.IsAny<ReadinessDecision>()))
            .Callback((ReadinessDecision row) => Add(row));
    }

    private void SetUpAssessmentRepository()
    {
        assessmentRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Of<Assessment>().SingleOrDefault(x => x.Id == id));
        assessmentRepository
            .Setup(x => x.FindByAppointmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid appointmentId, CancellationToken _) =>
                    Of<Assessment>().SingleOrDefault(x => x.AppointmentId == appointmentId)
            );
        assessmentRepository
            .Setup(x => x.ListByEnrollmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<Assessment>().Where(x => x.EnrollmentId == enrollmentId).ToArray()
            );
        assessmentRepository
            .Setup(x => x.ListAttemptsAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, Guid definitionVersionId, CancellationToken _) =>
                    Of<Assessment>()
                        .Where(x => x.EnrollmentId == enrollmentId && x.DefinitionVersionId == definitionVersionId)
                        .ToArray()
            );
        assessmentRepository
            .Setup(x => x.FindResultVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<AssessmentResultVersion>().SingleOrDefault(x => x.Id == id)
            );
        assessmentRepository
            .Setup(x => x.ListResultVersionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid assessmentId, CancellationToken _) =>
                    Of<AssessmentResultVersion>().Where(x => x.AssessmentId == assessmentId).ToArray()
            );
        assessmentRepository
            .Setup(x => x.ListResultVersionsOfEnrollmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<AssessmentResultVersion>().Where(x => x.EnrollmentId == enrollmentId).ToArray()
            );
        assessmentRepository
            .Setup(x => x.ListTopicResultsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> resultVersionIds, CancellationToken _) =>
                    Of<AssessmentTopicResult>().Where(x => resultVersionIds.Contains(x.ResultVersionId)).ToArray()
            );
        assessmentRepository.Setup(x => x.Add(It.IsAny<Assessment>())).Callback((Assessment row) => Add(row));
        assessmentRepository
            .Setup(x => x.Add(It.IsAny<AssessmentResultVersion>()))
            .Callback((AssessmentResultVersion row) => Add(row));
        assessmentRepository
            .Setup(x => x.Add(It.IsAny<AssessmentTopicResult>()))
            .Callback((AssessmentTopicResult row) => Add(row));
    }

    private void SetUpTrainingEvidenceRepository()
    {
        trainingEvidenceRepository
            .Setup(x => x.FindSnapshotAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid id, CancellationToken _) => Of<TrainingEvidenceSnapshot>().SingleOrDefault(x => x.Id == id)
            );
        trainingEvidenceRepository
            .Setup(x => x.ListCompletionReportsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid enrollmentId, CancellationToken _) =>
                    Of<TrainingEvidenceSnapshot>()
                        .Where(x => x.EnrollmentId == enrollmentId && x.Kind == EvidenceKind.CompletionReport)
                        .ToArray()
            );
        trainingEvidenceRepository
            .Setup(x => x.ListItemsAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid snapshotId, Guid enrollmentId, CancellationToken _) =>
                    Of<TrainingEvidenceItem>()
                        .Where(x => x.SnapshotId == snapshotId && x.EnrollmentId == enrollmentId)
                        .ToArray()
            );
        trainingEvidenceRepository
            .Setup(x => x.ListChecksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid snapshotId, CancellationToken _) =>
                    Of<TrainingEvidenceCheck>().Where(x => x.SnapshotId == snapshotId).ToArray()
            );
        trainingEvidenceRepository
            .Setup(x => x.ListDeclarationsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (IReadOnlyCollection<Guid> snapshotIds, CancellationToken _) =>
                    Of<ReportingDeclaration>().Where(x => snapshotIds.Contains(x.SnapshotId)).ToArray()
            );
        trainingEvidenceRepository
            .Setup(x => x.FindReleaseDecisionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid operationId, CancellationToken _) =>
                    Of<DocumentReleaseDecision>().SingleOrDefault(x => x.Id == operationId)
            );
        trainingEvidenceRepository
            .Setup(x => x.IsPublicationAcceptedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid snapshotId, CancellationToken _) =>
                    Of<DocumentReleaseDecision>()
                        .Where(x =>
                            x is { Purpose: "Publication" or "Withdrawal", Status: "Accepted" }
                            && x.SnapshotId == snapshotId
                        )
                        .OrderByDescending(x => x.DecidedAt)
                        .FirstOrDefault()
                        ?.Purpose == "Publication"
            );
        trainingEvidenceRepository
            .Setup(x => x.Add(It.IsAny<TrainingEvidenceSnapshot>()))
            .Callback((TrainingEvidenceSnapshot row) => Add(row));
        trainingEvidenceRepository
            .Setup(x => x.Add(It.IsAny<TrainingEvidenceItem>()))
            .Callback((TrainingEvidenceItem row) => Add(row));
        trainingEvidenceRepository
            .Setup(x => x.Add(It.IsAny<TrainingEvidenceCheck>()))
            .Callback((TrainingEvidenceCheck row) => Add(row));
        trainingEvidenceRepository
            .Setup(x => x.Add(It.IsAny<ReportingDeclaration>()))
            .Callback((ReportingDeclaration row) => Add(row));
        trainingEvidenceRepository
            .Setup(x => x.Add(It.IsAny<DocumentReleaseDecision>()))
            .Callback((DocumentReleaseDecision row) => Add(row));
    }

    private void SetUpLearningOperationRepository()
    {
        learningOperationRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid operationId, CancellationToken _) =>
                    Of<LearningOperation>().SingleOrDefault(x => x.Id == operationId)
            );
        learningOperationRepository
            .Setup(x => x.Add(It.IsAny<LearningOperation>()))
            .Callback((LearningOperation row) => Add(row));
    }

    private void SetUpAuditEventRepository()
    {
        auditEventRepository
            .Setup(x => x.Add(It.IsAny<LearningAuditEvent>()))
            .Callback((LearningAuditEvent row) => Add(row));
    }

    private void SetUpInboxRepository()
    {
        inboxRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Guid eventId, CancellationToken _) => Of<InboxMessage>().SingleOrDefault(x => x.Id == eventId)
            );
        inboxRepository.Setup(x => x.Add(It.IsAny<InboxMessage>())).Callback((InboxMessage row) => Add(row));
    }

    private void SetUpOutboxRepository()
    {
        outboxRepository.Setup(x => x.Add(It.IsAny<OutboxMessage>())).Callback((OutboxMessage row) => Add(row));
    }
}
