namespace Vairas.LearningTracking.Domain.Exceptions;

/// <summary>Something the operation depends on did not answer, or answered what cannot be trusted.</summary>
public sealed class ServiceUnavailableException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
