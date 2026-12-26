namespace Vairas.LearningTracking.Business.Models;

public sealed record TheoryCredit(
    TheoryTrainingRecord Record,
    TheoryRecordVersion Version,
    TheoryAttendance Attendance,
    bool Eligible
);
