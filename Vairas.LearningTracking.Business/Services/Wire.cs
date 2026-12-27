namespace Vairas.LearningTracking.Business.Services;

public static class Wire
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static string Save<T>(T value)
    {
        return JsonSerializer.Serialize(value, Json);
    }

    /// <summary>SHA-256 of the text in upper-case hexadecimal: the form every stored fingerprint and checksum has.</summary>
    public static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    public static T Read<T>(string value)
    {
        return JsonSerializer.Deserialize<T>(value, Json)
            ?? throw new ServiceUnavailableException(FailureReasons.InvalidStoredOutcome);
    }
}
