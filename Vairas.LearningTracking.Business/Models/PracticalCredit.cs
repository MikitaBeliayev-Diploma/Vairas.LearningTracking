namespace Vairas.LearningTracking.Business.Models;

public sealed record PracticalCredit(
    PracticalTrainingRecord Record,
    PracticalRecordVersion Version,
    PracticalRecordResponse[] Responses,
    bool Eligible
);
