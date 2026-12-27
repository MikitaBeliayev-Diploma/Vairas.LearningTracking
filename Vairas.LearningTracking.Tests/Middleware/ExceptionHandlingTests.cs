namespace Vairas.LearningTracking.Tests.Middleware;

[TestFixture, Category("Unit")]
public sealed class ExceptionHandlingTests
{
    private const string PublicRoute = "/api/v1/training-programs";
    private const string InternalRoute = "/internal/v1/scheduling/planning-inputs";

    private static async Task<(int Status, string Body)> Handle(
        Exception exception,
        CancellationToken aborted = default,
        string path = PublicRoute
    )
    {
        var http = new DefaultHttpContext { RequestAborted = aborted };
        http.Request.Path = path;
        http.Response.Body = new MemoryStream();
        await new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance).TryHandleAsync(
            http,
            exception,
            default
        );
        http.Response.Body.Position = 0;
        return (http.Response.StatusCode, await new StreamReader(http.Response.Body).ReadToEndAsync());
    }

    [TestCaseSource(nameof(Categories))]
    public async Task Each_application_category_maps_to_its_http_status_with_the_existing_code(
        (VairasBaseException Exception, int Status) item
    )
    {
        var (status, body) = await Handle(item.Exception, path: InternalRoute);
        Assert.That(status, Is.EqualTo(item.Status));
        Assert.That(body, Does.Contain("\"code\":\"" + item.Exception.Reason.Code + "\""));
    }

    [TestCaseSource(nameof(PublicCodes))]
    public async Task On_a_public_route_each_category_answers_its_own_code_and_names_the_reason_in_the_title(
        (VairasBaseException Exception, int Status, string Code) item
    )
    {
        var (status, body) = await Handle(item.Exception);
        using var problem = JsonDocument.Parse(body);
        Assert.That(status, Is.EqualTo(item.Status));
        Assert.That(problem.RootElement.GetProperty("code").GetString(), Is.EqualTo(item.Code));
        Assert.That(problem.RootElement.GetProperty("title").GetString(), Is.EqualTo(item.Exception.Reason.Message));
    }

    private static IEnumerable<(VairasBaseException, int, string)> PublicCodes()
    {
        return
        [
            (new BadRequestException(FailureReasons.IdempotencyKeyRequired), 400, "VALIDATION_FAILED"),
            (new UnauthorizedException(FailureReasons.SessionInvalid), 401, "AUTHENTICATION_REQUIRED"),
            (new ForbiddenException(FailureReasons.AccessDenied), 403, "ACCESS_DENIED"),
            (new NotFoundException(FailureReasons.NotFound), 404, "NOT_FOUND"),
            (new ConflictException(FailureReasons.RevisionConflict), 409, "RESOURCE_CONFLICT"),
            (
                new UnprocessableEntityException(
                    FailureReasons.ReportedByOwner("ASSESSMENT_NOT_READY", "The assessment is not ready.")
                ),
                422,
                "BUSINESS_RULE_REJECTED"
            ),
            (new ServiceUnavailableException(FailureReasons.DependencyUnavailable), 503, "DEPENDENCY_UNAVAILABLE"),
        ];
    }

    private static IEnumerable<(VairasBaseException, int)> Categories()
    {
        return
        [
            (new BadRequestException(FailureReasons.ValidationFailed), 400),
            (new UnauthorizedException(FailureReasons.SessionInvalid), 401),
            (new ForbiddenException(FailureReasons.AccessDenied), 403),
            (new NotFoundException(FailureReasons.NotFound), 404),
            (new ConflictException(FailureReasons.RevisionConflict), 409),
            (new UnprocessableEntityException(FailureReasons.ReportedByOwner("ASSESSMENT_NOT_READY")), 422),
            (new ServiceUnavailableException(FailureReasons.DependencyUnavailable), 503),
        ];
    }

    [Test]
    public async Task A_refusal_on_a_public_route_names_the_code_of_its_reason_beside_the_code_of_its_kind()
    {
        var refusal = new ConflictException(FailureReasons.TheoryRecordExists);

        var (_, publicBody) = await Handle(refusal);
        var (_, internalBody) = await Handle(refusal, path: InternalRoute);
        var (_, unexpectedBody) = await Handle(new InvalidOperationException("not a refusal"));
        using var onPublic = JsonDocument.Parse(publicBody);
        using var onInternal = JsonDocument.Parse(internalBody);
        using var unexpected = JsonDocument.Parse(unexpectedBody);
        Assert.Multiple(() =>
        {
            Assert.That(onPublic.RootElement.GetProperty("code").GetString(), Is.EqualTo("RESOURCE_CONFLICT"));
            Assert.That(onPublic.RootElement.GetProperty("reason").GetString(), Is.EqualTo("THEORY_RECORD_EXISTS"));
            // The services that call the internal routes read the reason from the code, as before.
            Assert.That(onInternal.RootElement.GetProperty("code").GetString(), Is.EqualTo("THEORY_RECORD_EXISTS"));
            Assert.That(onInternal.RootElement.TryGetProperty("reason", out _), Is.False);
            Assert.That(unexpected.RootElement.TryGetProperty("reason", out _), Is.False);
        });
    }

    [Test]
    public async Task A_broken_rule_of_the_journal_is_refused_with_422_and_never_reported_as_a_server_error()
    {
        var source = new LessonSourceSnapshot
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            LessonId = Guid.NewGuid(),
            InstructorId = Guid.NewGuid(),
        };
        var broken = Assert.Throws<UnprocessableEntityException>(() => LearningRules.TeachingMinutes(source, 45, null));

        var (publicStatus, publicBody) = await Handle(broken!);
        var (internalStatus, internalBody) = await Handle(broken!, path: InternalRoute);
        using var problem = JsonDocument.Parse(publicBody);
        Assert.Multiple(() =>
        {
            Assert.That(publicStatus, Is.EqualTo(422));
            Assert.That(problem.RootElement.GetProperty("code").GetString(), Is.EqualTo("BUSINESS_RULE_REJECTED"));
            Assert.That(
                problem.RootElement.GetProperty("title").GetString(),
                Is.EqualTo("Only a lesson that was actually completed can be recorded.")
            );
            Assert.That(internalStatus, Is.EqualTo(422));
            Assert.That(internalBody, Does.Contain("\"code\":\"COMPLETED_SOURCE_REQUIRED\""));
        });
    }

    [Test]
    public async Task Unexpected_failures_are_a_generic_500_without_internal_details()
    {
        var (status, body) = await Handle(
            new DbUpdateException(
                "secret-connection-detail",
                new PostgresException(
                    "secret-connection-detail",
                    "ERROR",
                    "ERROR",
                    "23514",
                    constraintName: "operation_resolution_time"
                )
            )
        );
        Assert.That(status, Is.EqualTo(500));
        Assert.That(body, Does.Contain("INTERNAL_ERROR"));
        Assert.That(
            body,
            Does.Not.Contain("secret-connection-detail")
                .And.Not.Contain("operation_resolution_time")
                .And.Not.Contain("23514")
        );
    }

    [Test]
    public async Task A_canceled_request_is_not_reported_as_a_server_error()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var (status, body) = await Handle(new OperationCanceledException(), source.Token);
        Assert.That(body, Is.Empty);
        Assert.That(status, Is.Not.EqualTo(500));
    }
}
