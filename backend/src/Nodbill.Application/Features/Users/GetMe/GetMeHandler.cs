using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Users.GetMe;

public record AgencySummary(Guid Id, string Name, Role Role);
public record MeResult(Guid Id, string Name, string? Email, List<AgencySummary> Agencies);

public class GetMeHandler(UserDirectory users, INodbillDb db)
{
    public async Task<MeResult> HandleAsync(CancellationToken ct)
    {
        var user = await users.ResolveAsync(ct);
        var agencies = await db.Memberships.Where(x => x.UserId == user.Id && x.RemovedAt == null).OrderBy(x => x.Organization.Name)
            .Select(x => new AgencySummary(x.OrganizationId, x.Organization.Name, x.Role)).ToListAsync(ct);
        return new MeResult(user.Id, user.DisplayName, user.Email, agencies);
    }
}
