namespace Vairas.LearningTracking.Business.Services;

public sealed class OperationJournal(
    IUnitOfWork unitOfWork,
    ILearningOperationRepository operationRepository,
    ILearningAdmission admission,
    IReadinessWithdrawal readinessWithdrawal,
    IAuditTrail auditTrail,
    TimeProvider clock
) : IOperationJournal
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private static string Fingerprint<T>(string command, Guid? target, T payload, LearningActor actor)
    {
        return Wire.Hash(
            Wire.Save(
                new
                {
                    command,
                    target,
                    actor.UserId,
                    actor.Channel,
                    payload,
                }
            )
        );
    }

    public async Task<CommandOutcome<TResult>> ExecuteAsync<TRequest, TResult>(
        Guid school,
        Guid operation,
        string command,
        Guid? target,
        TRequest payload,
        LearningActor actor,
        LearningAuthority authority,
        Func<Task<TResult>> apply,
        CancellationToken ct
    )
    {
        InputRules.RequireId(operation);
        admission.Admit(actor);
        if (authority.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AuthorityExpired);
        }

        var fingerprint = Fingerprint(command, target, payload, actor);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        admission.Admit(actor);
        if (authority.ValidUntil <= Now)
        {
            throw new ServiceUnavailableException(FailureReasons.AuthorityExpired);
        }

        var prior = await operationRepository.FindAsync(operation, ct);
        if (prior is not null)
        {
            if (prior.ActorId != actor.UserId || prior.Fingerprint != fingerprint)
            {
                throw new ConflictException(FailureReasons.IdempotencyKeyReused);
            }

            return new(Wire.Read<TResult>(prior.ResultJson), true);
        }
        await readinessWithdrawal.ObserveAuthorityAsync(school, authority, actor, ct);
        var result = await apply();
        operationRepository.Add(
            new LearningOperation
            {
                Id = operation,
                SchoolId = school,
                ActorId = actor.UserId,
                Fingerprint = fingerprint,
                Command = command,
                ResultJson = Wire.Save(result),
                ResultId = target ?? Guid.Empty,
                AppliedAt = Now,
            }
        );
        auditTrail.Record(school, actor, command, target ?? operation, operation);
        await transaction.CommitAsync(ct);
        return new(result, false);
    }
}
