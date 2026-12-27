namespace Vairas.LearningTracking.Domain.Exceptions;

/// <summary>The request is malformed or fails validation.</summary>
public sealed class BadRequestException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
