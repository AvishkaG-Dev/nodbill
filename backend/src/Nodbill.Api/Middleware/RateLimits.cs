using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Nodbill.Api.Middleware;

internal static class RateLimits
{
    /// <summary>For addresses that strangers could try again and again: invitation links and new organizations.</summary>
    public const string Invitations = "invitations";

    public static void AddInvitationRateLimit(this RateLimiterOptions options, int perMinute) => options.AddPolicy(Invitations, http =>
        RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) }));
}
