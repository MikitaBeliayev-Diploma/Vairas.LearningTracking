namespace Vairas.LearningTracking.Integrations;

/// <summary>
/// Base of the typed clients that call another Vairas service: sends JSON with a bearer token and turns every
/// transport failure into <see cref="ServiceUnavailableException"/>, so callers never see HTTP details.
/// </summary>
public abstract partial class DependencyClient(HttpClient http, IWorkloadTokenProvider tokens)
{
    /// <summary>Longer than any title a Vairas service writes; a longer one is not shown to a person.</summary>
    private const int LongestOwnerTitle = 200;

    private const string ProblemTitleField = "title";

    private static readonly JsonSerializerOptions ResponseJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Reads a resource. With <paramref name="userToken"/> the call is made as that user instead of as this service.
    /// </summary>
    protected Task<TResponse> GetAsync<TResponse>(
        string baseUrl,
        string path,
        CancellationToken ct,
        string? userToken = null
    )
    {
        return SendAsync<TResponse>(baseUrl, path, null, ct, userToken);
    }

    protected Task<TResponse> PostAsync<TResponse>(string baseUrl, string path, object body, CancellationToken ct)
    {
        return SendAsync<TResponse>(baseUrl, path, body, ct, null);
    }

    /// <summary>Fills the placeholders of a route, whatever the culture of the thread.</summary>
    protected static string Route(string format, params object[] values)
    {
        return string.Format(CultureInfo.InvariantCulture, format, values);
    }

    private async Task<TResponse> SendAsync<TResponse>(
        string baseUrl,
        string path,
        object? body,
        CancellationToken ct,
        string? userToken
    )
    {
        try
        {
            using var request = new HttpRequestMessage(
                body is null ? HttpMethod.Get : HttpMethod.Post,
                new Uri(new Uri(baseUrl), path)
            );
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            request.Headers.Authorization = new AuthenticationHeaderValue(
                SecurityConstants.BearerScheme,
                userToken ?? await tokens.GetAsync(ct)
            );
            using var response = await http.SendAsync(request, ct);
            await ThrowIfRefusedAsync(response, userToken is not null, ct);
            return await response.Content.ReadFromJsonAsync<TResponse>(ResponseJson, ct)
                ?? throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }
        catch (Exception e)
            when (e is HttpRequestException or JsonException
                || e is OperationCanceledException && !ct.IsCancellationRequested
            )
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable, e);
        }
    }

    private static async Task ThrowIfRefusedAsync(HttpResponseMessage response, bool asUser, CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        // A rejected user token means the user must sign in again. A rejected workload token is a fault of this
        // service and falls through to "unavailable".
        if (response.StatusCode == HttpStatusCode.Unauthorized && asUser)
        {
            throw new UnauthorizedException(FailureReasons.SessionInvalid);
        }

        // A business refusal of the owning service (409, 422) is a definite answer, not an outage. Its code and what
        // it said are passed on, so the person is told why (for example IDENTITY_UNRESOLVED). An owner never names
        // the data of another school in a refusal.
        if (
            response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity
            && await ReadRefusalAsync(response, ct) is { } reason
        )
        {
            throw response.StatusCode == HttpStatusCode.Conflict
                ? new ConflictException(reason)
                : new UnprocessableEntityException(reason);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }
    }

    private static async Task<FailureReason?> ReadRefusalAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (
                problem.RootElement.ValueKind != JsonValueKind.Object
                || !problem.RootElement.TryGetProperty(ApiConstants.ProblemCodeField, out var code)
                || code.ValueKind != JsonValueKind.String
                || !WellFormedCode().IsMatch(code.GetString()!)
            )
            {
                return null;
            }

            var title =
                problem.RootElement.TryGetProperty(ProblemTitleField, out var said)
                && said.ValueKind == JsonValueKind.String
                    ? said.GetString()
                    : null;
            return FailureReasons.ReportedByOwner(
                code.GetString()!,
                string.IsNullOrWhiteSpace(title) || title.Length > LongestOwnerTitle || title.Any(char.IsControl)
                    ? null
                    : title
            );
        }
        catch (JsonException)
        {
            return null;
        }
    }

    [GeneratedRegex("^[A-Z][A-Z_]{2,63}$")]
    private static partial Regex WellFormedCode();
}
