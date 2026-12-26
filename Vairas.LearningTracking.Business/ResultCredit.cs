namespace Vairas.LearningTracking.Business;

public sealed record ResultCredit(Assessment Attempt, AssessmentResultVersion Version, ResultStatus Status);
