namespace Vairas.LearningTracking.Business.Services;

public sealed class TrainingEnrollmentService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IStudentTrainingRepository trainingRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IProgrammeReader programmeReader,
    IProgramVersionReader programVersionReader,
    TimeProvider clock
) : ITrainingEnrollmentService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private DateOnly Today => LearningTime.Today(clock);

    /// <summary>The topics of the programme an enrollment follows, for whoever may act on that enrollment (the instructor records them).</summary>
    public async Task<TopicDto[]> EnrollmentTopicsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(enrollment);
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var training = await trainingRepository.FindAsync(enrollment, ct).RequiredAsync();
        if (training.ProgramVersionId is not Guid id)
        {
            throw new UnprocessableEntityException(FailureReasons.ProgrammeNotAssigned);
        }

        var version = await programRepository.FindVersionAsync(id, ct).RequiredAsync();
        var program = await programRepository.FindAsync(version.ProgramId, ct).RequiredAsync();
        return (await programVersionReader.ReadAsync(program, version, ct)).Curriculum.Topics;
    }

    public async Task<AssessmentDefinitionDto[]> EnrollmentDefinitionsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(enrollment);
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var training = await trainingRepository.FindAsync(enrollment, ct).RequiredAsync();
        if (training.ProgramVersionId is not Guid id)
        {
            throw new UnprocessableEntityException(FailureReasons.ProgrammeNotAssigned);
        }

        var version = await programRepository.FindVersionAsync(id, ct).RequiredAsync();
        var program = await programRepository.FindAsync(version.ProgramId, ct).RequiredAsync();
        return (await programVersionReader.ReadAsync(program, version, ct)).Curriculum.Assessments;
    }

    public async Task<CommandOutcome<TrainingEnrollmentDto>> StartAsync(
        StartTrainingCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(command.EnrollmentId);
        InputRules.RequireId(command.ProgramVersionId);
        var authority = await admission.AuthorizeAsync(command.SchoolId, actor, command.EnrollmentId, ct);
        authority.RequireAdministrator();
        authority.RequireActiveEnrollment();
        return await operationJournal.ExecuteAsync(
            command.SchoolId,
            operation,
            "StartTraining",
            command.EnrollmentId,
            command,
            actor,
            authority,
            async () =>
            {
                var version = await programRepository.FindVersionAsync(command.ProgramVersionId, ct).RequiredAsync();
                var program = await programRepository.FindAsync(version.ProgramId, ct).RequiredAsync();
                var policy = programmeReader.FindPolicy(program, version);
                var attestation = policy is null
                    ? null
                    : await programRepository.FindAttestationAsync(policy.VersionId, ct);
                if (
                    version.Status != ProgramStatus.Published
                    || version.EffectiveFrom > Today
                    || version.EffectiveTo < Today
                    || !version.LegalBasisVerified
                    || programmeReader.FindPolicy(program, version) is null
                    || program.CategoryCode != authority.Category
                )
                {
                    throw new UnprocessableEntityException(FailureReasons.ProgrammeNotApplicable);
                }

                if (policy is null || attestation?.Checksum != Wire.Hash(Wire.Save(policy)))
                {
                    throw new UnprocessableEntityException(FailureReasons.ChecklistVersionContentChanged);
                }

                if (
                    authority.ProgramVersionId != command.ProgramVersionId
                    || authority.GroupId is null
                    || authority.StudentId is null
                )
                {
                    throw new UnprocessableEntityException(FailureReasons.VerifiedSchoolAssociationRequired);
                }

                var training = await trainingRepository.FindAsync(command.EnrollmentId, ct);
                if (training is null)
                {
                    training = new StudentTraining
                    {
                        Id = command.EnrollmentId,
                        SchoolId = command.SchoolId,
                        StudentId = authority.StudentId.Value,
                        CategoryCode = authority.Category,
                        CreatedAt = Now,
                        DependencyRevision = 1,
                    };
                    trainingRepository.Add(training);
                }
                if (training.ProgramVersionId is not null && training.ProgramVersionId != version.Id)
                {
                    throw new ConflictException(FailureReasons.ProgrammeTransferUnsupported);
                }

                if (training.StudentId != authority.StudentId || training.CategoryCode != authority.Category)
                {
                    throw new ConflictException(FailureReasons.EnrollmentBindingChanged);
                }

                if (training.ProgramVersionId is null)
                {
                    training.ProgramVersionId = version.Id;
                    training.ProgramAssignedBy = actor.UserId;
                    training.ProgramAssignedAt = Now;
                }
                return new TrainingEnrollmentDto(
                    training.Id,
                    training.SchoolId,
                    training.StudentId,
                    training.ProgramVersionId,
                    training.DependencyRevision
                );
            },
            ct
        );
    }
}
