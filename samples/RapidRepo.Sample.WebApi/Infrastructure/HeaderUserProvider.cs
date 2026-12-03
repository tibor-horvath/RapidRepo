using RapidRepo.Auditing;

namespace RapidRepo.Sample.Infrastructure;

/// <summary>
/// Supplies the user that commits stamp on CreatedBy, ModifiedBy and DeletedBy.
/// </summary>
/// <remarks>
/// To keep the sample free of an identity provider, the user comes from an <c>X-User-Id</c> header. A real
/// application reads the signed-in user's claim instead, for example
/// <c>accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)</c>.
/// </remarks>
public sealed class HeaderUserProvider(IHttpContextAccessor accessor) : ICurrentUserProvider<Guid>
{
    public const string HeaderName = "X-User-Id";

    public Guid? GetCurrentUserId() =>
        Guid.TryParse(accessor.HttpContext?.Request.Headers[HeaderName], out var id) ? id : null;
}
