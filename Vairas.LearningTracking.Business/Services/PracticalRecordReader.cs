namespace Vairas.LearningTracking.Business.Services;

public sealed class PracticalRecordReader(
    ILessonSourceRepository sourceRepository,
    IPracticalRecordRepository practicalRepository,
    ITrainingCreditCalculator creditCalculator
) : IPracticalRecordReader
{
    /// <summary>A teacher who is not assigned to the learner's group still reads the records of the lessons that teacher gave.</summary>
    public async Task<bool> IsOwnLessonAsync(PracticalTrainingRecord record, LearningActor actor, CancellationToken ct)
    {
        if (actor.TeacherId is not Guid teacher || record.CurrentVersionId is not Guid current)
        {
            return false;
        }

        var version = await practicalRepository.FindVersionAsync(current, ct).RequiredAsync();
        return (await sourceRepository.FindSnapshotAsync(version.SourceSnapshotId, ct).RequiredAsync()).InstructorId
            == teacher;
    }

    public async Task<PracticalRecordResult> ReadAsync(PracticalTrainingRecord record, CancellationToken ct)
    {
        var fact = await practicalRepository
            .FindVersionAsync(record.CurrentVersionId ?? throw new NotFoundException(FailureReasons.NotFound), ct)
            .RequiredAsync();
        var topics = await practicalRepository.ListTopicsAsync(fact.Id, ct);
        var responses = await practicalRepository.ListResponsesOfVersionAsync(fact.Id, ct);
        var state =
            responses.Any(x => x.Response == ResponseKind.Dispute) ? "Disputed"
            : responses.Where(x => x.Response == ResponseKind.Confirm).Select(x => x.ActorRole).Distinct().Count() == 2
                ? "Confirmed"
            : "Pending";
        var credit = (await creditCalculator.CalculateAsync(record.EnrollmentId, ct))
            .Practical.Single(x => x.Record.Id == record.Id)
            .Eligible;
        if (state == "Confirmed" && !credit)
        {
            state = "RevalidationRequired";
        }

        return new(
            record.Id,
            record.EnrollmentId,
            record.Revision,
            fact.Version,
            state,
            new(
                fact.SchoolId,
                fact.EnrollmentId,
                fact.LessonId,
                fact.ProgramVersionId,
                fact.SourceSnapshotId,
                fact.TrainingMinutes ?? 0,
                fact.DistanceKm ?? 0,
                topics.Select(x => x.TopicId).Order().ToArray(),
                fact.DurationExplanation
            ),
            responses
                .OrderBy(x => x.Sequence)
                .Select(x => new ParticipantResponse(x.ActorRole, x.Response, fact.Version))
                .ToArray(),
            credit
        );
    }
}
