namespace Nodbill.Application.Common;

public enum ErrorKind { NotAvailable, NotAllowed, Invalid, Conflict, InvitationEnded, WrongPerson, EmailMissing, EmailNotReady, EmailFailed, FilesNotReady }

public record Error(ErrorKind Kind, string Message)
{
    /// <summary>The one answer for "does not exist" and "you may not see it", so nobody can tell them apart.</summary>
    public static readonly Error NotAvailable = new(ErrorKind.NotAvailable, "This page is not available");
    public static readonly Error NotAllowed = new(ErrorKind.NotAllowed, "Your user level does not allow this");
    public static readonly Error InvitationEnded = new(ErrorKind.InvitationEnded, "This invitation no longer works");
    public static Error Invalid(string message) => new(ErrorKind.Invalid, message);
    public static Error Conflict(string message) => new(ErrorKind.Conflict, message);
}

/// <summary>A value, or the reason there is none.</summary>
public readonly record struct Result<T>(T? Value, Error? Error)
{
    public static implicit operator Result<T>(T value) => new(value, null);
    public static implicit operator Result<T>(Error error) => new(default, error);
}

/// <summary>Success with nothing to return.</summary>
public readonly record struct Done;
