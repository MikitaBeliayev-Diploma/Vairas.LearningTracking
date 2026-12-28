namespace Vairas.LearningTracking.Business.Services;

public sealed class TrainingCreditCalculator(
    ILessonSourceRepository sourceRepository,
    IPracticalRecordRepository practicalRepository,
    ITheoryRecordRepository theoryRepository,
    IReadinessRepository readinessRepository,
    IAssessmentRepository assessmentRepository,
    IProgrammeReader programmeReader,
    TimeProvider clock
) : ITrainingCreditCalculator
{
    private DateOnly Today => LearningTime.Today(clock);

    /// <summary>
    /// The confirmed practical facts readiness is calculated from: every credited record version that carries training time.
    /// A change that leaves this unchanged (a new record awaiting confirmation, a zero-minute record, the first of two
    /// confirmations) is not a material change of a prerequisite fact.
    /// </summary>
    public async Task<string> CreditedFactsAsync(Guid enrollment, CancellationToken ct)
    {
        return string.Join(
            ',',
            (await CalculateAsync(enrollment, ct))
                .Practical.Where(x => x.Eligible && (x.Version.TrainingMinutes ?? 0) > 0)
                .Select(x => x.Version.Id)
                .Order()
        );
    }

    public async Task<CreditState> CalculateAsync(Guid enrollment, CancellationToken ct)
    {
        var (training, _, programme, policy) = await programmeReader.ResolveAsync(enrollment, ct, false);
        var applicable =
            policy is not null
            && programme.LegalBasisVerified
            && programme.Status != ProgramStatus.Draft
            && programme.EffectiveFrom <= Today
            && !(programme.EffectiveTo < Today);
        var practical = await practicalRepository.ListByEnrollmentAsync(enrollment, ct);
        var practicalIds = practical.Select(x => x.Id).ToArray();
        var versions = await practicalRepository.ListVersionsAsync(practicalIds, ct);
        var responses = await practicalRepository.ListResponsesOfRecordsAsync(practicalIds, ct);
        var attendance = await theoryRepository.ListAttendanceOfEnrollmentAsync(enrollment, ct);
        var theoryIds = attendance.Select(x => x.RecordVersionId).ToArray();
        var theoryVersions = await theoryRepository.ListVersionsByIdsAsync(theoryIds, ct);
        var theoryRecordIds = theoryVersions.Select(x => x.RecordId).ToArray();
        var theoryRecords = await theoryRepository.ListByIdsAsync(theoryRecordIds, ct);
        var lessons = practical
            .Select(x => x.LessonId)
            .Concat(theoryVersions.Select(x => x.LessonId))
            .Distinct()
            .ToArray();
        var sources = await sourceRepository.ListSnapshotsOfLessonsAsync(lessons, ct);
        var states = await sourceRepository.ListStatesAsync(lessons, ct);
        var p = practical
            .Select(record =>
            {
                var version = versions.Single(x => x.Id == record.CurrentVersionId);
                var source = sources.Single(x => x.Id == version.SourceSnapshotId);
                var state = states.SingleOrDefault(x => x.LessonId == record.LessonId);
                var rs = responses.Where(x => x.RecordVersionId == version.Id).ToArray();
                return new PracticalCredit(
                    record,
                    version,
                    rs,
                    applicable
                        && state is not null
                        && LearningRules.PracticalEligible(record, version, source, state, rs, training)
                );
            })
            .ToArray();
        var t = attendance
            .Where(row => theoryRecords.Any(record => record.CurrentVersionId == row.RecordVersionId))
            .Select(row =>
            {
                var version = theoryVersions.Single(x => x.Id == row.RecordVersionId);
                var record = theoryRecords.Single(x => x.Id == version.RecordId);
                var source = sources.Single(x => x.Id == version.SourceSnapshotId);
                var state = states.SingleOrDefault(x => x.LessonId == record.LessonId);
                return new TheoryCredit(
                    record,
                    version,
                    row,
                    applicable
                        && state is not null
                        && LearningRules.TheoryEligible(record, version, row, source, state, training)
                );
            })
            .ToArray();
        var attempts = await assessmentRepository.ListByEnrollmentAsync(enrollment, ct);
        var results = await assessmentRepository.ListResultVersionsOfEnrollmentAsync(enrollment, ct);
        var decisions = await readinessRepository.ListDecisionsAsync(enrollment, ct);
        var currentResults = attempts
            .Select(attempt =>
            {
                var result = results.Where(x => x.AssessmentId == attempt.Id).MaxBy(x => x.Version)!;
                return new ResultCredit(
                    attempt,
                    result,
                    LearningRules.HistoricalStatus(
                        result,
                        decisions.SingleOrDefault(x => x.Id == result.ReadinessDecisionId)
                    )
                );
            })
            .ToArray();
        return new(
            training,
            programme,
            policy,
            p,
            t,
            currentResults,
            t.Where(x => x.Eligible).DistinctBy(x => x.Record.LessonId).Sum(x => x.Version.TrainingMinutes),
            p.Where(x => x.Eligible).DistinctBy(x => x.Record.LessonId).Sum(x => x.Version.TrainingMinutes ?? 0),
            applicable && lessons.All(id => states.Any(x => x.LessonId == id && x.Freshness == Freshness.Current)),
            applicable
        );
    }
}
