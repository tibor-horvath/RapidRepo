using Microsoft.AspNetCore.Diagnostics;
using RapidRepo.Concurrency;
using RapidRepo.Sample.Endpoints;

namespace RapidRepo.Sample.Infrastructure;

/// <summary>Maps exceptions from commits to problem-details responses, once, instead of in every endpoint.</summary>
public sealed class RapidRepoExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        (int Status, string Title)? mapped = exception switch
        {
            ConcurrencyException => (StatusCodes.Status409Conflict, "The resource was changed by someone else. Reload it and try again."),
            OutOfStockException e => (StatusCodes.Status409Conflict, e.Message),
            _ => null,
        };
        if (mapped is not { } m) return false;

        context.Response.StatusCode = m.Status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = m.Status, Title = m.Title },
            Exception = exception,
        });
    }
}
