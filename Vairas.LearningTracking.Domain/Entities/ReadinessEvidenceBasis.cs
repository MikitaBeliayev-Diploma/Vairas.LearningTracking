namespace Vairas.LearningTracking.Domain.Entities;

public sealed class ReadinessEvidenceBasis : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid EvaluationId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public Guid? LessonId { get; set; }
    public Guid? PracticalRecordVersionId { get; set; }
    public Guid? TheoryAttendanceId { get; set; }
    public Guid? ResultVersionId { get; set; }
    public int? ObservedMinutes { get; set; }
}
