namespace Vairas.LearningTracking.Domain.Exceptions;

/// <summary>The caller is authenticated but may not do this.</summary>
public sealed class ForbiddenException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
