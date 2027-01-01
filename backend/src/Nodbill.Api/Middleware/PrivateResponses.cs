namespace Nodbill.Api.Middleware;

internal static class PrivateResponses
{
    /// <summary>Private data must not stay in a shared browser or proxy cache.</summary>
    public static void UsePrivateResponses(this IApplicationBuilder app) => app.Use((http, next) =>
    {
        http.Response.Headers.CacheControl = "no-store";
        http.Response.Headers.XContentTypeOptions = "nosniff";
        return next(http);
    });
}
