namespace Vairas.LearningTracking.Business;

public sealed record TheoryCredit(
    TheoryTrainingRecord Record,
    TheoryRecordVersion Version,
    TheoryAttendance Attendance,
    bool Eligible
);
