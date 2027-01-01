using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations.ChangeRole;

public class ChangeRoleHandler(ProjectAuthorizer access, INodbillDb db)
{
    public async Task<Result<Done>> HandleAsync(Guid membershipId, Role role, CancellationToken ct)
    {
        if (!access.Me.Role.SeesAllProjects() || !access.Me.CanGive(role)) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            var found = await PersonLookup.FindToChangeAsync(db, access, membershipId, ct);
            if (found.Error is { } error) return error;
            var person = found.Value!;
            if (person.Role.IsCustomer() != role.IsCustomer()) return Error.Invalid("A customer cannot become staff, or the other way round. Send a new invitation.");
            if (person.Role == role) return new Done();
            access.Record("person.role_changed", person.Id, detail: $"{person.Role} to {role}");
            person.Role = role;
            return new Done();
        }, ct);
    }
}
