namespace Vairas.LearningTracking.Mappings;

/// <summary>
/// Between the HTTP contract and the business layer. A part of a request body that is missing stays missing: the
/// service answers such a request as not valid.
/// </summary>
public static class DocumentMappings
{
    public static DocumentEvidenceCheck ToResponse(this DocumentEvidenceCheckDto dto)
    {
        return new(dto.Code, dto.Field, dto.Outcome, dto.Explanation);
    }

    public static DocumentEvidencePayload ToResponse(this DocumentEvidenceDto dto)
    {
        return new(
            dto.SchoolId,
            dto.EnrollmentId,
            dto.SnapshotId,
            dto.Kind,
            dto.DependencyRevision,
            dto.CurrentDependencyRevision,
            dto.Status,
            dto.IsCurrent,
            dto.SourcesVerified,
            dto.SourceSnapshotVersion,
            dto.SchemaVersion,
            dto.PreparedAt,
            dto.Rows.Select(x => x.ToResponse()).ToArray(),
            dto.Checks.Select(x => x.ToResponse()).ToArray(),
            dto.ProgramVersionId,
            dto.ChecklistVersionId,
            dto.RuleSources?.Select(x => x.ToResponse()).ToArray(),
            dto.PreparedBy,
            dto.ConfirmedTheoryMinutes,
            dto.ConfirmedPracticalMinutes
        );
    }

    public static DocumentEvidenceRow ToResponse(this DocumentEvidenceRowDto dto)
    {
        return new(
            dto.Kind,
            dto.ItemId,
            dto.LessonId,
            dto.State,
            dto.CreditedMinutes,
            dto.ActualStart,
            dto.ActualEnd,
            dto.DistanceKm,
            dto.Topics,
            dto.Confirmations,
            dto.Outcome,
            dto.Mark,
            dto.AssessedAt,
            dto.FactVersionId,
            dto.SourceSnapshotId
        );
    }

    public static DocumentEvidenceRuleSource ToResponse(this DocumentEvidenceRuleSourceDto dto)
    {
        return new(dto.Code, dto.SourceUri, dto.Edition, dto.Applicability, dto.VerifiedBy, dto.VerifiedAt);
    }

    public static DecideDocumentReleaseCommand ToCommand(this DocumentReleaseRequest request)
    {
        return new(
            request.SchoolId,
            request.EnrollmentId,
            request.SnapshotId,
            request.ExpectedDependencyRevision,
            request.DocumentVersionId,
            request.ActorUserId,
            request.Kind,
            request.ArtifactDigest,
            request.Purpose,
            request.TeacherId
        );
    }

    public static DocumentReleaseResponse ToResponse(this DocumentReleaseDto dto)
    {
        return new(dto.OperationId, dto.Status, dto.EvaluatedRevision, dto.DecidedAt, dto.Reason);
    }
}
