namespace Vairas.LearningTracking.Controllers;

/// <summary>
/// Common HTTP-level contract for MVC controllers: automatic model validation (converted to the VALIDATION_FAILED
/// problem by ExceptionHandlingConfiguration), binding-source inference and the helpers the controllers share.
/// Authorization stays on each controller.
/// </summary>
[ApiController]
public abstract class VairasApiBaseController : ControllerBase
{
    /// <summary>
    /// Reads the operation ID from the <c>Idempotency-Key</c> header. The same ID with the same command returns the
    /// stored answer instead of repeating the command.
    /// </summary>
    protected Guid Operation()
    {
        if (!Guid.TryParse(Request.Headers[ApiConstants.IdempotencyKeyHeader], out var id) || id == Guid.Empty)
        {
            throw new BadRequestException(FailureReasons.IdempotencyKeyRequired);
        }

        return id;
    }

    /// <summary>A command applied now answers 201 with the place of the result; a repeated one answers 200 with the stored result.</summary>
    protected ActionResult<T> CreatedOrReplay<T>(bool replayed, T response, string location)
    {
        return replayed ? Ok(response) : Created(location, response);
    }
}
