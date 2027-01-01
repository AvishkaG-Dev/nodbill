using Nodbill.Application.Common;

namespace Nodbill.Api.ErrorHandling;

internal static class Problems
{
    public static IResult ToProblem(this Error error)
    {
        var (status, type) = error.Kind switch
        {
            ErrorKind.NotAvailable => (404, "not-available"),
            ErrorKind.NotAllowed => (403, "not-allowed"),
            ErrorKind.WrongPerson => (403, "invitation-wrong-person"),
            ErrorKind.Invalid => (400, "invalid"),
            ErrorKind.Conflict => (409, "conflict"),
            ErrorKind.InvitationEnded => (410, "invitation-ended"),
            ErrorKind.EmailNotReady => (503, "email-not-ready"),
            _ => throw new InvalidOperationException($"No status for {error.Kind}."),
        };
        return Results.Problem(statusCode: status, title: error.Message, type: type);
    }

    public static IResult ToOk<T, TResponse>(this Result<T> result, Func<T, TResponse> map) =>
        result.Error is { } error ? error.ToProblem() : Results.Ok(map(result.Value!));

    public static IResult ToNoContent(this Result<Done> result) => result.Error?.ToProblem() ?? Results.NoContent();
}
