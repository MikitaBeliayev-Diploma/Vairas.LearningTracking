namespace Vairas.LearningTracking.Controllers.Journal.Requests;

/// <summary>Respond to the exact current aggregate revision; confirmations never carry forward to corrected facts.</summary>
public sealed record ConfirmationRequest(long Revision);
