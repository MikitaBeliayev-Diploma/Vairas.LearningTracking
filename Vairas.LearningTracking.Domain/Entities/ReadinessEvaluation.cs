namespace Vairas.LearningTracking.Domain.Entities;

public sealed class ReadinessEvaluation : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ReadinessId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public long DependencyRevision { get; set; }
    public FormalStatus FormalStatus { get; set; }
    public DateTimeOffset EvaluatedAt { get; set; }
    public required Guid EvaluatedBy { get; init; }
    public string Explanation { get; set; } = "";

    /// <summary>The training moved to a new revision without changing any fact this evaluation was made on.</summary>
    public void CarryForward(long dependencyRevision)
    {
        DependencyRevision = dependencyRevision;
    }
}
