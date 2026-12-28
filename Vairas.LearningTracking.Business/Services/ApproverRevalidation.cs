namespace Vairas.LearningTracking.Business.Services;

public sealed class ApproverRevalidation(
    IUnitOfWork unitOfWork,
    IReadinessRepository readinessRepository,
    ILearningOwners owners,
    IReadinessWithdrawal readinessWithdrawal,
    ITrainingCreditCalculator creditCalculator,
    TimeProvider clock
) : IApproverRevalidation
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task RevalidateAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct)
    {
        ReadinessDecision[] active;
        bool policyApplicable;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            active = (await readinessRepository.ListStandingApprovalsAsync(enrollment, ct)).ToArray();
            if (active.Length == 0)
            {
                return;
            }

            // Lesson sources are not judged here: one that changed or disappeared has already withdrawn the approval, and
            // one that cannot be read at the moment withdraws nothing.
            var c = await creditCalculator.CalculateAsync(enrollment, ct);
            policyApplicable = c.PolicyApplicable;
        }
        var authorized = policyApplicable;
        foreach (var approver in active.Select(x => x.ActorId).Distinct())
        {
            try
            {
                var a = await owners.ApproverAuthorityAsync(school, approver, enrollment, ct);
                if (
                    a.SchoolId != school
                    || a.ActorUserId != approver
                    || a.EnrollmentId != enrollment
                    || !a.Allowed
                    || !a.Assessor
                    || !a.Teacher
                    || a.ValidUntil <= Now
                )
                {
                    authorized = false;
                }
            }
            catch (VairasBaseException e) when (e is ForbiddenException or NotFoundException)
            {
                // Only School's answer withdraws an approval. When School is unavailable the exception reaches the
                // caller: nothing is written, and the event or the reconciliation repeats the check.
                authorized = false;
            }
        }
        if (authorized)
        {
            return;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        if ((await readinessRepository.ListStandingApprovalsAsync(enrollment, ct)).Count > 0)
        {
            await readinessWithdrawal.RecordChangeAsync(
                school,
                [enrollment],
                actor,
                "APPROVAL_AUTHORITY_OR_POLICY_UNVERIFIED",
                ct
            );
            await transaction.CommitAsync(ct);
        }
    }
}
