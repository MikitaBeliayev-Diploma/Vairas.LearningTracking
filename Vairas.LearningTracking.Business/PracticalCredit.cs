namespace Vairas.LearningTracking.Business;

public sealed record PracticalCredit(
    PracticalTrainingRecord Record,
    PracticalRecordVersion Version,
    PracticalRecordResponse[] Responses,
    bool Eligible
);
