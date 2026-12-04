using RapidRepo.Auditing;

namespace RapidRepo.Sample.Infrastructure;

/// <summary>
/// Rejects a write without a user before it reaches the unit of work. This stands in for <c>RequireAuthorization()</c>
/// in an application with real sign-in. <c>RequireCurrentUser</c> in Program.cs is the safety net behind it: a commit
/// that would stamp a user field with no user throws instead of writing <c>Guid.Empty</c>.
/// </summary>
public sealed class RequireUserFilter(ICurrentUserProvider<Guid> users) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        users.GetCurrentUserId() is null
            ? ValueTask.FromResult<object?>(Results.Problem(
                title: $"Send an {HeaderUserProvider.HeaderName} header with a GUID to write.",
                statusCode: StatusCodes.Status401Unauthorized))
            : next(context);
}
