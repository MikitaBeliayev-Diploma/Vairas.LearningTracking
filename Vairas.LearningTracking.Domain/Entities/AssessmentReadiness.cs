namespace Vairas.LearningTracking.Domain.Entities;

public sealed class AssessmentReadiness : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public Guid? CurrentEvaluationId { get; set; }
    public Guid? CurrentDecisionId { get; set; }
    public long Revision { get; set; }

    /// <summary>A new evaluation replaces the current one; the decision made on the earlier evaluation no longer applies.</summary>
    public void Evaluate(Guid evaluationId)
    {
        CurrentEvaluationId = evaluationId;
        CurrentDecisionId = null;
        Revision++;
    }

    /// <summary>Records the decision made on the current evaluation.</summary>
    public void Decide(Guid decisionId)
    {
        CurrentDecisionId = decisionId;
        Revision++;
    }
}
