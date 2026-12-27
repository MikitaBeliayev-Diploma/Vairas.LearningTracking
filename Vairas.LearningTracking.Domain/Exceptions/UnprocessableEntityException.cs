namespace Vairas.LearningTracking.Domain.Exceptions;

/// <summary>The request is well formed, but a rule of the training forbids it.</summary>
public sealed class UnprocessableEntityException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
