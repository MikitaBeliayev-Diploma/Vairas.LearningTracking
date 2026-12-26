namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TheoryTrainingRecord : ISchoolRow
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid LessonId { get; set; }
    public Guid? CurrentVersionId { get; set; }
    public long Revision { get; set; }
}
