using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;

namespace Nodbill.Application.Features.Users;

public class UserService(IUserContext user, INodbillDb db) : IUserService
{
    public async Task<MeResult> GetMeAsync(CancellationToken ct)
    {
        var organizations = await db.Memberships
            .IgnoreQueryFilters() // Every organization this person belongs to.
            .Where(x => x.UserId == user.UserId && x.RemovedAt == null)
            .OrderBy(x => x.Organization.Name)
            .Select(x => new OrganizationSummary(x.OrganizationId, x.Organization.Name, x.Role)).ToListAsync(ct);
        return new MeResult(user.UserId, user.DisplayName, user.Email, organizations);
    }
}
