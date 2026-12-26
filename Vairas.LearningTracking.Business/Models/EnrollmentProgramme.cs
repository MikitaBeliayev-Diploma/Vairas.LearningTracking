namespace Vairas.LearningTracking.Business.Models;

/// <summary>The training of an enrollment with the programme version it follows and the checklist of that version.</summary>
public sealed record EnrollmentProgramme(
    StudentTraining Training,
    TrainingProgram Program,
    TrainingProgramVersion Version,
    ChecklistPolicy? Policy
);
