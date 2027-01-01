using Nodbill.Contracts.Common;

namespace Nodbill.Contracts.Users;

public record MeResponse(Guid Id, string Name, string? Email, IReadOnlyList<MyOrganization> Organizations);
public record MyOrganization(Guid Id, string Name, UserRole Role);

/// <summary>Public settings the browser needs before anyone signs in. Nothing here is secret.</summary>
public record SignInConfigResponse(string Mode, string? ClientId, string? Authority, string? Scope);
