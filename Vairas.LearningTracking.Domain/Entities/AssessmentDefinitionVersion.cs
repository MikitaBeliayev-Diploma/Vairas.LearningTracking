namespace Vairas.LearningTracking.Domain.Entities;

public sealed class AssessmentDefinitionVersion : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid DefinitionId { get; init; }
    public required Guid ProgramId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public string Name { get; set; } = "";
    public TrainingKind TrainingKind { get; set; }
    public AssessmentStage Stage { get; set; }
    public int MinimumMark { get; set; }
    public int MaximumMark { get; set; }
    public int PassingMark { get; set; }
    public bool RequiredForCompletion { get; set; }

    /// <summary>A mark is recorded on the scale this version of the assessment was published with.</summary>
    public void RequireMark(int mark)
    {
        if (mark < MinimumMark || mark > MaximumMark)
        {
            throw new UnprocessableEntityException(FailureReasons.MarkOutsidePinnedScale);
        }
    }
}
