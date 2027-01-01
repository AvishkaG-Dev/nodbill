using Microsoft.EntityFrameworkCore;
using Nodbill.Domain.Customers;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Users;
using Nodbill.Infrastructure.Persistence;

namespace Nodbill.TestHost;

/// <summary>Fictional sample data from the release plan.</summary>
public static class Seed
{
    public static readonly Guid Northpine = Guid.Parse("10000000-0000-4000-8000-000000000001");
    public static readonly Guid Redwood = Guid.Parse("10000000-0000-4000-8000-000000000002");
    public static readonly Guid StoreRefresh = Guid.Parse("20000000-0000-4000-8000-000000000001");
    public static readonly Guid LoyaltyApp = Guid.Parse("20000000-0000-4000-8000-000000000002");
    public static readonly Guid BookingSite = Guid.Parse("20000000-0000-4000-8000-000000000003");
    public static readonly Guid EmailCampaign = Guid.Parse("20000000-0000-4000-8000-000000000004");
    public static readonly Guid HarborBooks = Guid.Parse("30000000-0000-4000-8000-000000000001");
    public static readonly Guid GreenFernCafe = Guid.Parse("30000000-0000-4000-8000-000000000002");
    public static readonly Guid RedwoodHarborBooks = Guid.Parse("30000000-0000-4000-8000-000000000003");

    /// <summary>A fixed ID per person and organization, so tests can name a membership.</summary>
    public static Guid MembershipId(string person, Guid orgId) =>
        Guid.Parse($"40000000-0000-4000-8000-{Array.FindIndex(TestSignIn.People, p => p.Key == person) + 1:d6}{(orgId == Northpine ? 1 : 2):d6}");

    public static async Task RunAsync(NodbillDbContext db)
    {
        if (await db.Organizations.AnyAsync()) return;
        var now = new DateTimeOffset(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);
        var users = TestSignIn.People.Where(p => p.Key is not ("kim" or "pat" or "rae")).ToDictionary(p => p.Key, p => new User { Id = Guid.CreateVersion7(), DisplayName = p.Name, Email = p.Email, CreatedAt = now });
        foreach (var person in TestSignIn.People.Where(p => users.ContainsKey(p.Key)))
            db.Add(new ExternalIdentity { Id = Guid.CreateVersion7(), User = users[person.Key], TenantId = TestSignIn.TenantId, ObjectId = person.ObjectId });

        db.AddRange(new Organization { Id = Northpine, Name = "Northpine Agency", CreatedAt = now }, new Organization { Id = Redwood, Name = "Redwood Digital", CreatedAt = now });
        db.AddRange(new Customer { Id = HarborBooks, OrganizationId = Northpine, Name = "Harbor Books", ContactName = "Alex Morgan", ContactEmail = "alex@harborbooks.example" },
            new Customer { Id = GreenFernCafe, OrganizationId = Northpine, Name = "Green Fern Cafe" },
            new Customer { Id = RedwoodHarborBooks, OrganizationId = Redwood, Name = "Harbor Books" });
        db.AddRange(new Project { Id = StoreRefresh, OrganizationId = Northpine, CustomerId = HarborBooks, Name = "Store refresh", DueDate = new(2027, 2, 26),
                StartDate = new(2027, 1, 18), HourlyRate = 40, AgreedPrice = 3200, PlannedHours = 80,
                AgreedScope = "New product page. Checkout redesign with two rounds of visual changes. Launch checklist. Exports and reports are not included." },
            new Project { Id = LoyaltyApp, OrganizationId = Northpine, CustomerId = HarborBooks, Name = "Loyalty app", DueDate = new(2027, 3, 5) },
            new Project { Id = BookingSite, OrganizationId = Northpine, CustomerId = GreenFernCafe, Name = "Booking site", DueDate = new(2027, 3, 26) },
            new Project { Id = EmailCampaign, OrganizationId = Redwood, CustomerId = RedwoodHarborBooks, Name = "Email campaign" });

        Join("dana", Northpine, Role.Owner);
        Join("chris", Northpine, Role.Manager, null, StoreRefresh, LoyaltyApp, BookingSite);
        Join("sam", Northpine, Role.TeamMember, null, StoreRefresh, LoyaltyApp, BookingSite);
        Join("jo", Northpine, Role.TeamMember, null, StoreRefresh, LoyaltyApp);
        Join("robin", Northpine, Role.Finance, null, StoreRefresh, LoyaltyApp, BookingSite);
        Join("alex", Northpine, Role.CustomerApprover, HarborBooks, StoreRefresh, LoyaltyApp);
        Join("nina", Redwood, Role.Owner);
        Join("alex", Redwood, Role.CustomerApprover, RedwoodHarborBooks, EmailCampaign);
        await db.SaveChangesAsync();

        void Join(string person, Guid orgId, Role role, Guid? customerId = null, params Guid[] projects)
        {
            var id = MembershipId(person, orgId);
            db.Add(new Membership { Id = id, OrganizationId = orgId, UserId = users[person].Id, Role = role, CustomerId = customerId, JoinedAt = now });
            foreach (var projectId in projects) db.Add(new ProjectAccess { OrganizationId = orgId, ProjectId = projectId, MembershipId = id, AddedAt = now });
        }
    }
}
