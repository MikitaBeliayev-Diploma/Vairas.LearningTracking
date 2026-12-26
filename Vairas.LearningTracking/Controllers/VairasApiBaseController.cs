namespace Vairas.LearningTracking.Controllers;

/// <summary>
/// Common HTTP-level contract for MVC controllers: automatic model validation and binding-source inference, plus the
/// server-resolved actor and the mandatory Idempotency-Key header. Authorization stays on each controller.
/// </summary>
[ApiController]
public abstract class VairasApiBaseController(ILearningActorFactory actors) : ControllerBase
{
    protected Task<LearningActor> Actor(CancellationToken ct) => actors.CreateAsync(HttpContext, ct);

    protected Guid Operation()
    {
        if (!Guid.TryParse(Request.Headers["Idempotency-Key"], out var id) || id == Guid.Empty)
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
