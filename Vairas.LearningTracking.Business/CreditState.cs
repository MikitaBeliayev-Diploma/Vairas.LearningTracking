namespace Vairas.LearningTracking.Business;

public sealed record CreditState(
    StudentTraining Training,
    TrainingProgramVersion Version,
    ChecklistPolicy? Policy,
    PracticalCredit[] Practical,
    TheoryCredit[] Theory,
    ResultCredit[] Results,
    int TheoryMinutes,
    int PracticalMinutes,
    bool SourcesVerified
);
