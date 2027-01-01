using System.Data.Common;
using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Nodbill.Application.Authorization;

namespace Nodbill.Api.ErrorHandling;

/// <summary>
/// Catches everything the services did not expect. Logs the full error, and answers with a short message and the trace ID that finds it in the log.
/// Expected errors, such as "not allowed", are results and go through <see cref="Problems"/>.
/// </summary>
internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problems, IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        // A malformed request is the caller's mistake, and the framework already knows its status.
        if (exception is BadHttpRequestException) return false;

        var traceId = Activity.Current?.Id ?? http.TraceIdentifier;
        var user = http.RequestServices.GetRequiredService<UserContext>();
        // IDs only: no names, emails or request bodies in the log.
        logger.LogError(exception, "Unexpected error in {Method} {Path}. Trace {TraceId}, user {UserId}, organization {OrganizationId}",
            http.Request.Method, http.Request.Path, traceId, user.CurrentUserId, user.FilterOrganizationId);

        var (status, type, title) = IsDatabaseUnavailable(exception)
            ? (StatusCodes.Status503ServiceUnavailable, "unavailable", "Nodbill is not available right now. Please try again in a minute.")
            : (StatusCodes.Status500InternalServerError, "unexpected", "Something went wrong on our side. Please try again.");
        http.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Type = type,
                Title = title,
                // The real reason helps while developing. Live, it could reveal private details.
                Detail = environment.IsDevelopment() ? $"{exception.GetType().Name}: {exception.Message}" : null,
                Extensions = { ["traceId"] = traceId },
            },
        });
    }

    private static bool IsDatabaseUnavailable(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
            if (exception is DbException { IsTransient: true }) return true;
        return false;
    }
}
