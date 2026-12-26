namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>A programme version with its topics, assessments, requirements, rule sources and planning policies.</summary>
public interface IProgramVersionReader
{
    Task<ProgramVersionResponse> ReadAsync(TrainingProgram p, TrainingProgramVersion v, CancellationToken ct);
}
