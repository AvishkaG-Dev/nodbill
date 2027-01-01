using System.Security.Claims;
using Nodbill.Application.Abstractions.Identity;

namespace Nodbill.Api.Authentication;

/// <summary>Reads the checked token. The access policy already made sure that "tid" and "oid" are valid.</summary>
internal sealed class CurrentActor(IHttpContextAccessor http) : ICurrentActor
{
    private ClaimsPrincipal User => http.HttpContext?.User ?? throw new InvalidOperationException("There is no request.");
    public Guid TenantId => Guid.Parse(User.FindFirst("tid")!.Value);
    public Guid ObjectId => Guid.Parse(User.FindFirst("oid")!.Value);
    public string? Name => User.FindFirst("name")?.Value;
    public string? Email => User.FindFirst("email")?.Value.Trim().ToLowerInvariant() is { Length: > 0 } email ? email : null;
}
