using Microsoft.AspNetCore.Diagnostics;

namespace ExpenseSplitter.Api.Errors;

/// <summary>
/// Answers a domain rejection that reached the pipeline unhandled with 400 rather than 500.
/// </summary>
/// <remarks>
/// <para>
/// The endpoints already catch what the domain refuses and report it against the request field
/// that caused it, which is a better answer than anything this can produce. This is the safety
/// net: a validation the endpoints forgot surfaces as "your request was wrong, here is why"
/// instead of an opaque server error.
/// </para>
/// <para>
/// It reads a domain rejection as the client's fault, which is true of everything arriving from a
/// request but not of a rejection raised while rebuilding stored data — an expense hand-edited in
/// the database into an unbalanced state would be blamed on the caller. That trade is deliberate:
/// a missed input check is by far the likelier of the two, and it is the one worth answering well.
/// </para>
/// <para>
/// Anything else is left alone and travels on, so a genuine fault still ends in a 500 instead of
/// being dressed up as a bad request.
/// </para>
/// </remarks>
internal sealed class DomainExceptionHandler(ILogger<DomainExceptionHandler> logger) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (!DomainErrors.IsRejection(exception))
        {
            return false;
        }

        // Logged as a warning: the request was refused as intended, yet reaching this handler at
        // all means an endpoint let something through that it should have reported itself.
        logger.LogWarning(
            exception,
            "A domain rejection reached the pipeline unhandled while serving {Method} {Path}.",
            httpContext.Request.Method,
            httpContext.Request.Path);

        await Results
            .Problem(
                title: "The request was refused.",
                detail: DomainErrors.Describe(exception),
                statusCode: StatusCodes.Status400BadRequest)
            .ExecuteAsync(httpContext);

        return true;
    }
}
