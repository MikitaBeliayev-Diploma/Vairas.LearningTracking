namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Stores the marks by topic of an assessment result after checking them against the assessment definition.</summary>
public interface IAssessmentTopicMarks
{
    Task RecordAsync(
        AssessmentDefinitionVersion definition,
        AssessmentResultVersion version,
        TopicMarkInput[]? marks,
        CancellationToken ct
    );
}
