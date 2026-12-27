namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Which journal records and assessment results count for an enrollment right now.</summary>
public interface ITrainingCreditCalculator
{
    /// <summary>
    /// The confirmed practical facts readiness is calculated from: every credited record version that carries training time.
    /// A change that leaves this unchanged (a new record awaiting confirmation, a zero-minute record, the first of two
    /// confirmations) is not a material change of a prerequisite fact.
    /// </summary>
    Task<string> CreditedFactsAsync(Guid enrollment, CancellationToken ct);

    Task<CreditState> CalculateAsync(Guid enrollment, CancellationToken ct);
}
