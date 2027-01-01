namespace Nodbill.Application.Features.Users;

/// <summary>The signed-in person.</summary>
public interface IUserService
{
    /// <summary>The person and their organizations.</summary>
    Task<MeResult> GetMeAsync(CancellationToken ct);
}
