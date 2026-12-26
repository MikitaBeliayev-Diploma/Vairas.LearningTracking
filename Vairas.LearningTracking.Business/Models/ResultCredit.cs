namespace Vairas.LearningTracking.Business.Models;

public sealed record ResultCredit(Assessment Attempt, AssessmentResultVersion Version, ResultStatus Status);
