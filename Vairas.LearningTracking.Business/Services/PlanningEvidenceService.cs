namespace Vairas.LearningTracking.Business.Services;

public sealed class PlanningEvidenceService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IStudentTrainingRepository trainingRepository,
    IReadinessRepository readinessRepository,
    ILearningOwners owners,
    ILearningAdmission admission,
    IProgrammeReader programmeReader,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    TimeProvider clock
) : IPlanningEvidenceService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private DateOnly Today => LearningTime.Today(clock);

    public async Task<ProgrammeApplicabilityDto> ApplicabilityAsync(
        CheckProgrammeApplicabilityCommand command,
        CancellationToken ct
    )
    {
        InputRules.RequireId(command.SchoolId);
        InputRules.RequireId(command.EnrollmentId);
        InputRules.RequireId(command.GroupId);
        InputRules.RequireId(command.ProgramVersionId);
        var a = await owners.AuthorityAsync(
            command.SchoolId,
            Guid.Empty,
            command.EnrollmentId,
            null,
            command.GroupId,
            ct
        );
        if (
            a.SchoolId != command.SchoolId
            || a.EnrollmentId != command.EnrollmentId
            || a.GroupId != command.GroupId
            || a.ValidUntil <= Now
            || !a.Allowed
            || a.EnrollmentStatus != "Active"
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidProspectiveAssociation);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(command.SchoolId, false, ct);
        var v = await programRepository.FindVersionAsync(command.ProgramVersionId, ct).RequiredAsync();
        var p = await programRepository.FindAsync(v.ProgramId, ct).RequiredAsync();
        var policy = programmeReader.FindPolicy(p, v);
        var training = await trainingRepository.FindAsync(command.EnrollmentId, ct);
        var attestation = policy is null ? null : await programRepository.FindAttestationAsync(policy.VersionId, ct);
        var allowed =
            v.Status == ProgramStatus.Published
            && v.LegalBasisVerified
            && v.EffectiveFrom <= Today
            && !(v.EffectiveTo < Today)
            && policy is not null
            && attestation?.Checksum == Wire.Hash(Wire.Save(policy))
            && p.CategoryCode == a.Category
            && (training?.ProgramVersionId is null || training.ProgramVersionId == v.Id);
        return new(
            allowed,
            command.SchoolId,
            command.EnrollmentId,
            command.GroupId,
            command.ProgramVersionId,
            a.ValidUntil < Now.AddSeconds(30) ? a.ValidUntil : Now.AddSeconds(30)
        );
    }

    public async Task<TrainingRequirementEvidenceDto> RequirementAsync(
        CheckTrainingRequirementCommand r,
        CancellationToken ct
    )
    {
        InputRules.RequireId(r.SchoolId);
        InputRules.RequireId(r.EnrollmentId);
        InputRules.RequireId(r.ActorUserId);
        if (!Enum.IsDefined(r.Kind))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var actor = new LearningActor(
            Guid.Empty,
            r.ActorUserId,
            null,
            null,
            Now.AddSeconds(30),
            Guid.NewGuid().ToString("D"),
            Channel.Integration
        );
        var authority = await admission.AuthorizeAsync(r.SchoolId, actor, r.EnrollmentId, ct);
        authority.RequireAdministrator();
        authority.RequireActiveEnrollment();
        await using (await unitOfWork.BeginTransactionAsync(r.SchoolId, false, ct))
        {
            if ((await trainingRepository.FindAsync(r.EnrollmentId, ct))?.ProgramVersionId is null)
            {
                return new(r.SchoolId, r.EnrollmentId, r.Kind, false, Now.AddSeconds(20));
            }
        }

        await lessonSources.RefreshAsync(r.SchoolId, r.EnrollmentId, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(r.SchoolId, false, ct);
        var c = await creditCalculator.CalculateAsync(r.EnrollmentId, ct);
        // Applicable requirements of this kind: the confirmed-minute requirement, or a required assessment of the same kind that is
        // not yet passed (an additional lesson may prepare for it). Unverified sources/policy leave the requirement outstanding:
        // Learning never declares training complete without verified evidence.
        var minutesOutstanding =
            r.Kind == TrainingKind.Practical
                ? c.PracticalMinutes < c.Version.RequiredPracticalMinutes
                : c.TheoryMinutes < c.Version.RequiredTheoryMinutes;
        var assessments = (await programRepository.ListRequiredDefinitionVersionsAsync(c.Version.Id, ct))
            .Where(x => x.TrainingKind == r.Kind)
            .ToArray();
        var assessmentOutstanding = assessments.Any(d =>
            !c.Results.Any(x =>
                x.Attempt.DefinitionVersionId == d.Id
                && x.Status == ResultStatus.Recorded
                && x.Version.Outcome == Outcome.Passed
            )
        );
        var outstanding = !c.SourcesVerified || minutesOutstanding || assessmentOutstanding;
        return new(r.SchoolId, r.EnrollmentId, r.Kind, outstanding, Now.AddSeconds(20));
    }

    public async Task<AssessmentEvidenceDto> AssessmentEvidenceAsync(
        CheckAssessmentEvidenceCommand value,
        CancellationToken ct
    )
    {
        var r = value.Request;
        InputRules.RequireId(value.ActorUserId);
        InputRules.RequireId(r.SchoolId);
        InputRules.RequireId(r.EnrollmentId);
        var actor = new LearningActor(
            Guid.Empty,
            value.ActorUserId,
            null,
            null,
            Now.AddSeconds(30),
            Guid.NewGuid().ToString("D"),
            Channel.Integration
        );
        var authority = await admission.AuthorizeAsync(r.SchoolId, actor, r.EnrollmentId, ct, r.TeacherId);
        authority.RequireAdministrator();
        authority.RequireActiveEnrollment();
        await lessonSources.RefreshAsync(r.SchoolId, r.EnrollmentId, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(r.SchoolId, false, ct);
        var (training, _, version, _) = await programmeReader.ResolveAsync(r.EnrollmentId, ct);
        var definition = await programRepository
            .FindDefinitionVersionAsync(r.AssessmentDefinitionVersionId, ct)
            .RequiredAsync();
        if (definition.ProgramVersionId != version.Id || r.StartsAt >= r.EndsAt || r.StartsAt < Now)
        {
            throw new UnprocessableEntityException(FailureReasons.AssessmentNotApplicable);
        }

        var c = await creditCalculator.CalculateAsync(training.Id, ct);
        // US-010 / AC-025: a repeated assessment is applicable only while this enrollment's assessment requirement is outstanding;
        // Scheduling then rejects the allocation (ASSESSMENT_NOT_READY) and writes nothing.
        var outstanding = !c.Results.Any(x =>
            x.Attempt.DefinitionVersionId == definition.Id
            && x.Status == ResultStatus.Recorded
            && x.Version.Outcome == Outcome.Passed
        );
        var allowed = outstanding;
        if (definition.Stage == AssessmentStage.Final)
        {
            var evaluation = await readinessRepository.FindEvaluationAsync(r.ReadinessEvaluationId, ct).RequiredAsync();
            var root = await readinessRepository.FindAsync(evaluation.ReadinessId, ct).RequiredAsync();
            var decision = root.CurrentDecisionId is Guid id
                ? await readinessRepository.FindDecisionAsync(id, ct).RequiredAsync()
                : null;
            allowed =
                outstanding
                && evaluation.EnrollmentId == training.Id
                && evaluation.DefinitionVersionId == definition.Id
                && root.CurrentEvaluationId == evaluation.Id
                && evaluation.DependencyRevision == training.DependencyRevision
                && decision?.Decision == Decision.Approved
                && decision.InvalidatedAt is null
                && c.SourcesVerified
                && ReadinessRules
                    .Evaluate(c, await programRepository.ListRequirementsOfDefinitionAsync(definition.Id, ct))
                    .All(x => x.Status == FormalStatus.Satisfied);
        }
        return new(
            r.SchoolId,
            training.Id,
            definition.Id,
            r.ReadinessEvaluationId,
            training.StudentId,
            definition.TrainingKind,
            training.CategoryCode,
            allowed,
            true,
            Now.AddSeconds(20)
        );
    }
}
