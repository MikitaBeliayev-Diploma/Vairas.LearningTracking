namespace Vairas.LearningTracking.Business.Constants;

/// <summary>The names of the events this service publishes. Other services subscribe by these names.</summary>
public static class LearningEventTypes
{
    public const string TrainingEvidenceInvalidated = "TrainingEvidenceInvalidated";
    public const string PracticalRecordConfirmed = "PracticalRecordConfirmed";
    public const string PracticalRecordRevised = "PracticalRecordRevised";
    public const string AssessmentPassed = "AssessmentPassed";
    public const string AssessmentFailed = "AssessmentFailed";
    public const string AssessmentResultRevised = "AssessmentResultRevised";
}
