using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Domain.Users;

namespace Nodbill.Application.Authorization;

/// <summary>Finds the Nodbill person for the current sign-in, and creates one on the first visit.</summary>
public class UserDirectory(INodbillDb db, AccessScope scope, ICurrentActor actor, TimeProvider clock)
{
    public async Task<User> ResolveAsync(CancellationToken ct)
    {
        var user = await FindAsync(ct);
        if (user is null)
        {
            // Entra sends "unknown" when the sign-up page did not ask for a name.
            var name = string.IsNullOrWhiteSpace(actor.Name) || actor.Name == "unknown" ? actor.Email ?? "New person" : actor.Name.Trim();
            // The same email in another identity is a different person. Accounts are never merged by email.
            user = new User { Id = Guid.CreateVersion7(), DisplayName = name.Length <= 200 ? name : name[..200], Email = actor.Email, CreatedAt = clock.GetUtcNow() };
            var identity = new ExternalIdentity { Id = Guid.CreateVersion7(), User = user, TenantId = actor.TenantId, ObjectId = actor.ObjectId };
            if (!await db.TryAddIdentityAsync(identity, ct))
                user = await FindAsync(ct) ?? throw new InvalidOperationException("Could not create the user.");
        }
        else if (actor.Email is not null && user.Email != actor.Email)
        {
            // Keeps the address current, and fills it in if an earlier sign-in came without one.
            user.Email = actor.Email;
            await db.SaveChangesAsync(ct);
        }
        scope.UserId = user.Id;
        scope.Email = actor.Email;
        return user;
    }

    private Task<User?> FindAsync(CancellationToken ct) => db.ExternalIdentities
        .Where(x => x.TenantId == actor.TenantId && x.ObjectId == actor.ObjectId).Select(x => x.User).SingleOrDefaultAsync(ct);
}
