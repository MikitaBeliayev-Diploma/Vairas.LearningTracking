namespace Vairas.LearningTracking.Business.Services;

public sealed class AssessmentTopicMarks(
    ITrainingProgramRepository programRepository,
    IAssessmentRepository assessmentRepository
) : IAssessmentTopicMarks
{
    public async Task RecordAsync(
        AssessmentDefinitionVersion definition,
        AssessmentResultVersion version,
        TopicMarkInput[]? marks,
        CancellationToken ct
    )
    {
        if (marks is null)
        {
            return;
        }

        if (
            marks.Length > 500
            || marks.Any(x => x is null)
            || marks.Select(x => x.AssessmentTopicId).Distinct().Count() != marks.Length
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var topics = await programRepository.ListAssessmentTopicsOfDefinitionAsync(definition.Id, ct);
        foreach (var mark in marks)
        {
            definition.RequireMark(mark.Mark);
            if (!topics.Any(x => x.Id == mark.AssessmentTopicId))
            {
                throw new UnprocessableEntityException(FailureReasons.AssessmentTopicMismatch);
            }

            assessmentRepository.Add(
                new AssessmentTopicResult
                {
                    Id = Guid.NewGuid(),
                    SchoolId = version.SchoolId,
                    ResultVersionId = version.Id,
                    DefinitionVersionId = definition.Id,
                    AssessmentTopicId = mark.AssessmentTopicId,
                    Mark = mark.Mark,
                    Comment = mark.Comment,
                }
            );
        }
    }
}
