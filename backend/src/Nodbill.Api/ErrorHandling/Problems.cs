using Microsoft.AspNetCore.Mvc;
using Nodbill.Application.Common;

namespace Nodbill.Api.ErrorHandling;

internal static class Problems
{
    public static ObjectResult ToProblem(this Error error)
    {
        var (status, type) = error.Kind switch
        {
            ErrorKind.NotAvailable => (404, "not-available"),
            ErrorKind.NotAllowed => (403, "not-allowed"),
            ErrorKind.WrongPerson => (403, "invitation-wrong-person"),
            ErrorKind.EmailMissing => (403, "email-missing"),
            ErrorKind.Invalid => (400, "invalid"),
            ErrorKind.Conflict => (409, "conflict"),
            ErrorKind.InvitationEnded => (410, "invitation-ended"),
            ErrorKind.EmailNotReady => (503, "email-not-ready"),
            ErrorKind.EmailFailed => (503, "email-failed"),
            ErrorKind.FilesNotReady => (503, "files-not-ready"),
            _ => throw new InvalidOperationException($"No status for {error.Kind}."),
        };
        return new ObjectResult(new ProblemDetails { Status = status, Title = error.Message, Type = type })
        {
            StatusCode = status, ContentTypes = { "application/problem+json" },
        };
    }

    public static ActionResult<TResponse> ToOk<T, TResponse>(this Result<T> result, Func<T, TResponse> map) =>
        result.Error is { } error ? error.ToProblem() : new OkObjectResult(map(result.Value!));

    public static ActionResult<TResponse> ToCreated<T, TResponse>(this Result<T> result, Func<T, TResponse> map) =>
        result.Error is { } error ? error.ToProblem() : new ObjectResult(map(result.Value!)) { StatusCode = StatusCodes.Status201Created };

    public static ActionResult ToNoContent(this Result<Done> result) =>
        result.Error is { } error ? error.ToProblem() : new NoContentResult();
}
