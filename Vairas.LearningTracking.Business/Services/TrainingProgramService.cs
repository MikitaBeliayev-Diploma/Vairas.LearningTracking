namespace Vairas.LearningTracking.Business.Services;

public sealed class TrainingProgramService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IStudentTrainingRepository trainingRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IProgrammeReader programmeReader,
    TimeProvider clock
) : ITrainingProgramService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private DateOnly Today => LearningTime.Today(clock);

    private static ProgramResponse ProgramDto(TrainingProgram p) =>
        new(p.Id, p.SchoolId, p.CategoryCode, p.Name, p.Revision);

    public async Task<CommandResult<ProgramResponse>> CreateProgramAsync(
        CreateProgramRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireText(request.Name, 200);
        InputRules.RequireText(request.CategoryCode, 16);
        var authority = await admission.AuthorizeAsync(request.SchoolId, actor, null, ct);
        authority.RequireAdministrator();
        return await operationJournal.ExecuteAsync(
            request.SchoolId,
            operation,
            "CreateProgram",
            null,
            request,
            actor,
            authority,
            () =>
            {
                var program = new TrainingProgram
                {
                    Id = Guid.NewGuid(),
                    SchoolId = request.SchoolId,
                    CategoryCode = request.CategoryCode.Trim(),
                    Name = request.Name.Trim(),
                    Revision = 1,
                    CreatedAt = Now,
                };
                programRepository.Add(program);
                return Task.FromResult(ProgramDto(program));
            },
            ct
        );
    }

    public async Task<ProgramResponse[]> ProgramsAsync(Guid school, LearningActor actor, CancellationToken ct)
    {
        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return (await programRepository.ListAsync(ct)).OrderBy(x => x.Name).Select(ProgramDto).ToArray();
    }

    public async Task<ProgramVersionResponse[]> ProgramVersionsAsync(
        Guid school,
        Guid program,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var root = await programRepository.FindAsync(program, ct).RequiredAsync();
        var versions = await programRepository.ListVersionsAsync(program, ct);
        var result = new List<ProgramVersionResponse>();
        foreach (var version in versions.OrderByDescending(x => x.Version))
        {
            result.Add(await VersionDto(root, version, ct));
        }

        return result.ToArray();
    }

    private static void ValidateDraft(ProgramVersionRequest r)
    {
        InputRules.RequireText(r.PathwayCode, 80);
        InputRules.RequireId(r.ChecklistVersionId);
        if (
            r.Topics is null
            || r.Assessments is null
            || r.Sources is null
            || r.PlanningPolicies is null
            || r.Topics.Length > 500
            || r.Assessments.Length > 100
            || r.Sources.Length > 100
            || r.PlanningPolicies.Length != 2
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        if (
            r.Topics.Any(x => x is null)
            || r.Assessments.Any(x => x is null || x.Requirements is null || x.TopicIds is null)
            || r.Sources.Any(x => x is null)
            || r.PlanningPolicies.Any(x => x is null)
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        if (
            r.Topics.Select(x => x.TopicId).Distinct().Count() != r.Topics.Length
            || r.Topics.Select(x => x.Key).Distinct().Count() != r.Topics.Length
            || r.Assessments.Select(x => x.DefinitionVersionId).Distinct().Count() != r.Assessments.Length
            || r.Assessments.Select(x => x.Code).Distinct().Count() != r.Assessments.Length
            || r.Sources.Select(x => x.SourceId).Distinct().Count() != r.Sources.Length
            || r.PlanningPolicies.Select(x => x.Kind).Distinct().Count() != 2
        )
        {
            throw new BadRequestException(FailureReasons.DuplicateCurriculumIdentity);
        }

        foreach (var t in r.Topics)
        {
            InputRules.RequireId(t.TopicId);
            InputRules.RequireText(t.Key, 80);
            InputRules.RequireText(t.Name, 200);
        }
        foreach (var d in r.Assessments)
        {
            InputRules.RequireId(d.DefinitionId);
            InputRules.RequireId(d.DefinitionVersionId);
            InputRules.RequireText(d.Code, 80);
            InputRules.RequireText(d.Name, 200);
            if (
                !Enum.IsDefined(d.TrainingKind)
                || !Enum.IsDefined(d.Stage)
                || d.TopicIds.Any(x => !r.Topics.Any(t => t.TopicId == x))
                || d.TopicIds.Distinct().Count() != d.TopicIds.Length
                || d.Requirements.Length > 100
            )
            {
                throw new BadRequestException(FailureReasons.ValidationFailed);
            }

            if (
                d.Requirements.Any(x => x is null)
                || d.Requirements.Select(x => x.Code).Distinct().Count() != d.Requirements.Length
            )
            {
                throw new BadRequestException(FailureReasons.ValidationFailed);
            }

            foreach (var requirement in d.Requirements)
            {
                InputRules.RequireId(requirement.RequirementId);
                InputRules.RequireText(requirement.Code, 80);
            }
        }
        foreach (var source in r.Sources)
        {
            InputRules.RequireId(source.SourceId);
            InputRules.RequireText(source.RuleCode, 80);
            InputRules.RequireText(source.SourceUri, 2000);
            InputRules.RequireText(source.Edition, 200);
            InputRules.RequireText(source.Applicability);
            InputRules.RequireText(source.UnitDescription, 120);
        }
    }

    public async Task<CommandResult<ProgramVersionResponse>> SaveVersionAsync(
        Guid program,
        Guid? versionId,
        ProgramVersionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(program);
        ValidateDraft(request);
        var authority = await admission.AuthorizeAsync(request.SchoolId, actor, null, ct);
        authority.RequireAdministrator();
        return await operationJournal.ExecuteAsync(
            request.SchoolId,
            operation,
            versionId is null ? "CreateProgramVersion" : "EditProgramDraft",
            versionId ?? program,
            request,
            actor,
            authority,
            async () =>
            {
                var root = await programRepository.FindAsync(program, ct).RequiredAsync();
                if (root.Revision != request.ExpectedRevision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                TrainingProgramVersion v;
                if (versionId is Guid existing)
                {
                    v = await programRepository.FindVersionAsync(existing, ct).RequiredAsync();
                    if (v.ProgramId != program || v.Status != ProgramStatus.Draft)
                    {
                        throw new ConflictException(FailureReasons.PublishedCurriculumImmutable);
                    }

                    await programRepository.RemoveCurriculumAsync(existing, ct);
                    await unitOfWork.SaveChangesAsync(ct);
                }
                else
                {
                    var prior = await programRepository.ListVersionsAsync(program, ct);
                    v = new TrainingProgramVersion
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = request.SchoolId,
                        ProgramId = program,
                        Version = prior.Count == 0 ? 1 : prior.Max(x => x.Version) + 1,
                        CreatedBy = actor.UserId,
                        CreatedAt = Now,
                    };
                    programRepository.Add(v);
                }
                v.PathwayCode = request.PathwayCode;
                v.RequiredTheoryMinutes = request.RequiredTheoryMinutes;
                v.RequiredPracticalMinutes = request.RequiredPracticalMinutes;
                v.TheoryMinutesPerUnit = request.TheoryMinutesPerUnit;
                v.PracticalMinutesPerUnit = request.PracticalMinutesPerUnit;
                v.EffectiveFrom = request.EffectiveFrom;
                v.EffectiveTo = request.EffectiveTo;
                v.JournalChecklistVersionId = request.ChecklistVersionId;
                v.LegalBasisVerified = request.Sources.Length > 0 && request.Sources.All(x => x.Verified);
                // The SQL-owned deferred FK graph is not an EF navigation graph. Persist the Draft parent before its immediate immutability guards inspect children.
                await unitOfWork.SaveChangesAsync(ct);
                foreach (var t in request.Topics)
                {
                    programRepository.Add(
                        new TrainingTopic
                        {
                            Id = t.TopicId,
                            SchoolId = v.SchoolId,
                            ProgramVersionId = v.Id,
                            TopicKey = t.Key,
                            Name = t.Name,
                            Description = t.Description,
                        }
                    );
                }

                foreach (var x in request.Sources)
                {
                    programRepository.Add(
                        new ProgramRuleSource
                        {
                            Id = x.SourceId,
                            SchoolId = v.SchoolId,
                            ProgramVersionId = v.Id,
                            RuleCode = x.RuleCode,
                            SourceUri = x.SourceUri,
                            SourceEdition = x.Edition,
                            Applicability = x.Applicability,
                            UnitDescription = x.UnitDescription,
                            EffectiveFrom = x.EffectiveFrom,
                            EffectiveTo = x.EffectiveTo,
                            VerifiedBy = x.Verified ? actor.UserId : null,
                            VerifiedAt = x.Verified ? Now : null,
                        }
                    );
                }

                foreach (var d in request.Assessments)
                {
                    var stable = await programRepository.FindDefinitionAsync(d.DefinitionId, ct);
                    if (stable is null)
                    {
                        // The code names the assessment inside its programme, whichever version it appears in.
                        if (await programRepository.FindDefinitionByCodeAsync(program, d.Code, ct) is not null)
                        {
                            throw new ConflictException(FailureReasons.AssessmentCodeTaken);
                        }

                        programRepository.Add(
                            new AssessmentDefinition
                            {
                                Id = d.DefinitionId,
                                SchoolId = v.SchoolId,
                                ProgramId = program,
                                Code = d.Code,
                            }
                        );
                    }
                    else if (stable.ProgramId != program || stable.Code != d.Code)
                    {
                        throw new ConflictException(FailureReasons.AssessmentIdentityMismatch);
                    }

                    programRepository.Add(
                        new AssessmentDefinitionVersion
                        {
                            Id = d.DefinitionVersionId,
                            SchoolId = v.SchoolId,
                            ProgramId = program,
                            ProgramVersionId = v.Id,
                            DefinitionId = d.DefinitionId,
                            Name = d.Name,
                            TrainingKind = d.TrainingKind,
                            Stage = d.Stage,
                            MinimumMark = d.MinimumMark,
                            MaximumMark = d.MaximumMark,
                            PassingMark = d.PassingMark,
                            RequiredForCompletion = d.RequiredForCompletion,
                        }
                    );
                    foreach (var topic in d.TopicIds)
                    {
                        programRepository.Add(
                            new AssessmentTopic
                            {
                                Id = Guid.NewGuid(),
                                SchoolId = v.SchoolId,
                                ProgramVersionId = v.Id,
                                DefinitionVersionId = d.DefinitionVersionId,
                                TopicId = topic,
                            }
                        );
                    }

                    foreach (var r in d.Requirements)
                    {
                        programRepository.Add(
                            new AdmissionRequirement
                            {
                                Id = r.RequirementId,
                                SchoolId = v.SchoolId,
                                ProgramVersionId = v.Id,
                                DefinitionVersionId = d.DefinitionVersionId,
                                Code = r.Code,
                                Kind = r.Kind,
                                MinimumMinutes = r.MinimumMinutes,
                                MinimumMark = r.MinimumMark,
                                PrerequisiteDefinitionVersionId = r.PrerequisiteDefinitionVersionId,
                            }
                        );
                    }
                }
                foreach (var p in request.PlanningPolicies)
                {
                    programRepository.Add(
                        new LessonPlanningPolicy
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = v.SchoolId,
                            ProgramVersionId = v.Id,
                            Kind = p.Kind,
                            LessonMinutes = p.LessonMinutes,
                            AllowShortFinalLesson = p.AllowShortFinalLesson,
                            MinimumFinalLessonMinutes = p.MinimumFinalLessonMinutes,
                        }
                    );
                }

                root.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                return await VersionDto(root, v, ct);
            },
            ct
        );
    }

    private async Task<ProgramVersionResponse> VersionDto(
        TrainingProgram p,
        TrainingProgramVersion v,
        CancellationToken ct
    )
    {
        var topics = await programRepository.ListTopicsAsync(v.Id, ct);
        var definitions = await programRepository.ListDefinitionVersionsAsync(v.Id, ct);
        var stable = await programRepository.ListDefinitionsAsync(p.Id, ct);
        var assessmentTopics = await programRepository.ListAssessmentTopicsAsync(v.Id, ct);
        var requirements = await programRepository.ListRequirementsAsync(v.Id, ct);
        var sources = await programRepository.ListRuleSourcesAsync(v.Id, ct);
        var planning = await programRepository.ListPlanningPoliciesAsync(v.Id, ct);
        var curriculum = new ProgramVersionRequest(
            p.SchoolId,
            p.Revision,
            v.PathwayCode,
            v.RequiredTheoryMinutes,
            v.RequiredPracticalMinutes,
            v.TheoryMinutesPerUnit,
            v.PracticalMinutesPerUnit,
            v.EffectiveFrom,
            v.EffectiveTo,
            v.JournalChecklistVersionId ?? Guid.Empty,
            topics
                .OrderBy(x => x.TopicKey)
                .Select(x => new TopicInput(x.Id, x.TopicKey, x.Name, x.Description))
                .ToArray(),
            definitions
                .OrderBy(x => x.Name)
                .Select(d => new DefinitionInput(
                    d.DefinitionId,
                    d.Id,
                    stable.Single(x => x.Id == d.DefinitionId).Code,
                    d.Name,
                    d.TrainingKind,
                    d.Stage,
                    d.MinimumMark,
                    d.MaximumMark,
                    d.PassingMark,
                    d.RequiredForCompletion,
                    assessmentTopics.Where(x => x.DefinitionVersionId == d.Id).Select(x => x.TopicId).Order().ToArray(),
                    requirements
                        .Where(x => x.DefinitionVersionId == d.Id)
                        .OrderBy(x => x.Code)
                        .Select(x => new RequirementInput(
                            x.Id,
                            x.Code,
                            x.Kind,
                            x.MinimumMinutes,
                            x.PrerequisiteDefinitionVersionId,
                            x.MinimumMark
                        ))
                        .ToArray()
                ))
                .ToArray(),
            sources
                .OrderBy(x => x.RuleCode)
                .Select(x => new RuleSourceInput(
                    x.Id,
                    x.RuleCode,
                    x.SourceUri,
                    x.SourceEdition,
                    x.Applicability,
                    x.EffectiveFrom,
                    x.EffectiveTo,
                    x.UnitDescription,
                    x.VerifiedAt is not null
                ))
                .ToArray(),
            planning
                .OrderBy(x => x.Kind)
                .Select(x => new PlanningPolicyInput(
                    x.Kind,
                    x.LessonMinutes,
                    x.AllowShortFinalLesson,
                    x.MinimumFinalLessonMinutes
                ))
                .ToArray()
        );
        return new(v.Id, p.Id, p.SchoolId, v.Version, v.Status, p.Revision, curriculum);
    }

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
        return (await VersionDto(program, version, ct)).Curriculum.Topics;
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
        return (await VersionDto(program, version, ct)).Curriculum.Assessments;
    }

    public async Task<ProgramVersionResponse> VersionAsync(
        Guid school,
        Guid version,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var v = await programRepository.FindVersionAsync(version, ct).RequiredAsync();
        return await VersionDto(await programRepository.FindAsync(v.ProgramId, ct).RequiredAsync(), v, ct);
    }

    public async Task<CommandResult<ProgramVersionResponse>> LifecycleAsync(
        Guid school,
        Guid version,
        string action,
        RevisionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        if (action is not ("publish" or "retire"))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            action,
            version,
            request,
            actor,
            authority,
            async () =>
            {
                var v = await programRepository.FindVersionAsync(version, ct).RequiredAsync();
                var p = await programRepository.FindAsync(v.ProgramId, ct).RequiredAsync();
                if (p.Revision != request.ExpectedRevision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                if (action == "publish")
                {
                    if (v.Status != ProgramStatus.Draft)
                    {
                        throw new ConflictException(FailureReasons.NotDraft);
                    }

                    LearningRules.Curriculum(
                        v,
                        await programRepository.ListDefinitionVersionsAsync(version, ct),
                        await programRepository.ListRequirementsAsync(version, ct),
                        await programRepository.ListRuleSourcesAsync(version, ct),
                        await programRepository.ListPlanningPoliciesAsync(version, ct),
                        Today
                    );
                    var policy = programmeReader.FindPolicy(p, v)
                        ?? throw new UnprocessableEntityException(FailureReasons.VerifiedChecklistRequired);
                    var attestation = await programRepository.FindAttestationAsync(policy.VersionId, ct);
                    var checksum = Wire.Hash(Wire.Save(policy));
                    if (attestation is not null && attestation.Checksum != checksum)
                    {
                        throw new UnprocessableEntityException(FailureReasons.ChecklistVersionContentChanged);
                    }

                    if (attestation is null)
                    {
                        programRepository.Add(
                            new PolicyAttestation
                            {
                                Id = policy.VersionId,
                                SchoolId = school,
                                Checksum = checksum,
                                AttestedAt = Now,
                            }
                        );
                    }

                    var programs = await programRepository.ListByCategoryAsync(p.CategoryCode, ct);
                    var ids = programs.Select(x => x.Id).ToArray();
                    var published = await programRepository.ListPublishedVersionsAsync(ids, v.PathwayCode, ct);
                    if (
                        published.Any(x =>
                            (x.EffectiveTo is null || x.EffectiveTo >= v.EffectiveFrom)
                            && (v.EffectiveTo is null || v.EffectiveTo >= x.EffectiveFrom)
                        )
                    )
                    {
                        throw new ConflictException(FailureReasons.PublishedPeriodOverlap);
                    }

                    v.Status = ProgramStatus.Published;
                    v.PublishedBy = actor.UserId;
                    v.PublishedAt = Now;
                }
                else
                {
                    InputRules.RequireText(request.Reason);
                    if (v.Status != ProgramStatus.Published)
                    {
                        throw new ConflictException(FailureReasons.NotPublished);
                    }

                    v.Status = ProgramStatus.Retired;
                    v.RetiredAt = LearningTime.NotBefore(Now, v.PublishedAt);
                }
                p.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                return await VersionDto(p, v, ct);
            },
            ct
        );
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
