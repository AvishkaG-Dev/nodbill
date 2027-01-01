using Microsoft.AspNetCore.Http.HttpResults;
using Nodbill.Application.Common;

namespace Nodbill.Api.ErrorHandling;

internal static class Problems
{
    public static ProblemHttpResult ToProblem(this Error error)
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
            _ => throw new InvalidOperationException($"No status for {error.Kind}."),
        };
        return TypedResults.Problem(statusCode: status, title: error.Message, type: type);
    }

    public static Results<Ok<TResponse>, ProblemHttpResult> ToOk<T, TResponse>(this Result<T> result, Func<T, TResponse> map) =>
        result.Error is { } error ? error.ToProblem() : TypedResults.Ok(map(result.Value!));

    public static Results<NoContent, ProblemHttpResult> ToNoContent(this Result<Done> result) =>
        result.Error is { } error ? error.ToProblem() : TypedResults.NoContent();
}
