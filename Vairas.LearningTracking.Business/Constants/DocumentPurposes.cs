namespace Vairas.LearningTracking.Business.Constants;

/// <summary>What Document Management asks a decision about a document for.</summary>
public static class DocumentPurposes
{
    /// <summary>Asked when an administrator publishes a version that was reviewed.</summary>
    public const string Publication = "Publication";

    /// <summary>Asked when a published version is selected or downloaded.</summary>
    public const string CurrentUse = "CurrentUse";

    /// <summary>Told when an administrator withdraws a published version; it is recorded, not judged.</summary>
    public const string Withdrawal = "Withdrawal";
}
