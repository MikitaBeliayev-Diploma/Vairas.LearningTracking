namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The programme version an enrollment is trained by, with the journal checklist that applies to it.</summary>
public interface IProgrammeReader
{
    Task<EnrollmentProgramme> ResolveAsync(Guid enrollment, CancellationToken ct, bool requireApplicable = true);

    ChecklistPolicy? FindPolicy(TrainingProgram p, TrainingProgramVersion v);
}
