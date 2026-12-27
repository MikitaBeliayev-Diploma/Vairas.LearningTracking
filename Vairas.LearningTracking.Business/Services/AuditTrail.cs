namespace Vairas.LearningTracking.Business.Services;

public sealed class AuditTrail(IAuditEventRepository auditRepository, TimeProvider clock) : IAuditTrail
{
    public void Record(
        Guid school,
        LearningActor actor,
        string action,
        Guid target,
        Guid? operation = null,
        string? reason = null,
        Guid? source = null,
        long? dependency = null
    )
    {
        auditRepository.Add(
            new LearningAuditEvent
            {
                Id = Guid.NewGuid(),
                SchoolId = school,
                ActorId = actor.UserId,
                OccurredAt = clock.GetUtcNow(),
                Channel = actor.Channel,
                Action = action,
                TargetType = "Learning",
                TargetId = target,
                Outcome = "Applied",
                CorrelationId = Guid.TryParse(actor.CorrelationId, out var c) ? c : Guid.NewGuid(),
                CommandId = operation,
                Reason = reason,
                SourceSnapshotId = source,
                DependencyRevision = dependency,
            }
        );
    }
}
