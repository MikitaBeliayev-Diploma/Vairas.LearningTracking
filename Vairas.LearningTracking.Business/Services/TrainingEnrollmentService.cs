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
    public async Task<TopicInput[]> EnrollmentTopicsAsync(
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

    public async Task<DefinitionInput[]> EnrollmentDefinitionsAsync(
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

    public async Task<CommandResult<TrainingEnrollmentResponse>> StartAsync(
        StartTrainingRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(request.EnrollmentId);
        InputRules.RequireId(request.ProgramVersionId);
        var authority = await admission.AuthorizeAsync(request.SchoolId, actor, request.EnrollmentId, ct);
        authority.RequireAdministrator();
        authority.RequireActiveEnrollment();
        return await operationJournal.ExecuteAsync(
            request.SchoolId,
            operation,
            "StartTraining",
            request.EnrollmentId,
            request,
            actor,
            authority,
            async () =>
            {
                var version = await programRepository.FindVersionAsync(request.ProgramVersionId, ct).RequiredAsync();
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
                    authority.ProgramVersionId != request.ProgramVersionId
                    || authority.GroupId is null
                    || authority.StudentId is null
                )
                {
                    throw new UnprocessableEntityException(FailureReasons.VerifiedSchoolAssociationRequired);
                }

                var training = await trainingRepository.FindAsync(request.EnrollmentId, ct);
                if (training is null)
                {
                    training = new StudentTraining
                    {
                        Id = request.EnrollmentId,
                        SchoolId = request.SchoolId,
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
                return new TrainingEnrollmentResponse(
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
