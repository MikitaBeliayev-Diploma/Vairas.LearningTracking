namespace Vairas.LearningTracking.Business.Services;

public sealed class ProgrammeReader(
    ITrainingProgramRepository programRepository,
    IStudentTrainingRepository trainingRepository,
    IChecklistRegistry policies,
    TimeProvider clock
) : IProgrammeReader
{
    private DateOnly Today => LearningTime.Today(clock);

    public async Task<EnrollmentProgramme> ResolveAsync(
        Guid enrollment,
        CancellationToken ct,
        bool requireApplicable = true
    )
    {
        var training = await trainingRepository.FindAsync(enrollment, ct).RequiredAsync();
        if (training.ProgramVersionId is not Guid versionId)
        {
            throw new UnprocessableEntityException(FailureReasons.ProgrammeNotAssigned);
        }

        var version = await programRepository.FindVersionAsync(versionId, ct).RequiredAsync();
        var program = await programRepository.FindAsync(version.ProgramId, ct).RequiredAsync();
        var policy = FindPolicy(program, version);
        if (policy is not null)
        {
            var attestation = await programRepository.FindAttestationAsync(policy.VersionId, ct);
            if (attestation?.Checksum != Wire.Hash(Wire.Save(policy)))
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

        return new(training, program, version, policy);
    }

    public ChecklistPolicy? FindPolicy(TrainingProgram p, TrainingProgramVersion v)
    {
        return v.JournalChecklistVersionId is Guid id
            ? policies.Find(id, p.SchoolId, p.CategoryCode, v.PathwayCode, Today)
            : null;
    }
}
