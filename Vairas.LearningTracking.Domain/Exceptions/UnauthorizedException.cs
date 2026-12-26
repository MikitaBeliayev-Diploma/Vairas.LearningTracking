namespace Vairas.LearningTracking.Domain.Exceptions;

/// <summary>The caller is not authenticated, or the session or identity can no longer be trusted.</summary>
public sealed class UnauthorizedException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
