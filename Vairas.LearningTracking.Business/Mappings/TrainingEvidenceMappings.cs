namespace Vairas.LearningTracking.Business.Mappings;

public static class TrainingEvidenceMappings
{
    public static EvidenceResponse ToResponse(
        TrainingEvidenceSnapshot snapshot,
        IEnumerable<TrainingEvidenceCheck> checks,
        bool current
    )
    {
        return new(
            snapshot.Id,
            snapshot.EnrollmentId,
            snapshot.ProgramVersionId,
            snapshot.Kind,
            snapshot.Status,
            snapshot.DependencyRevision,
            snapshot.ChecklistVersionId,
            current,
            checks
                .OrderBy(x => x.CheckCode)
                .ThenBy(x => x.FieldCode)
                .Select(x => new EvidenceCheckResult(
                    x.CheckCode,
                    x.FieldCode,
                    x.CheckScope,
                    x.EvidenceItemId,
                    x.Outcome,
                    x.Explanation
                ))
                .ToArray(),
            snapshot.SchoolId
        );
    }
}
