using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Authorization;
using Nodbill.Infrastructure.Persistence;
using Nodbill.TestHost;

namespace Nodbill.IntegrationTests.Persistence;

/// <summary>Uses the owner connection, which skips row-level security, so only the global filter is tested.</summary>
public class OrganizationFilterTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private readonly UserContext _user = new();
    private NodbillDbContext Db() => new(new DbContextOptionsBuilder<NodbillDbContext>().UseNpgsql(api.OwnerConnection).Options, _user);

    [Fact]
    public async Task Queries_return_only_the_open_organization()
    {
        await using var db = Db();
        _user.UseOrganization(Seed.Northpine);
        Assert.Equal((3, 2), (await db.Projects.CountAsync(), await db.Customers.CountAsync()));
        _user.UseOrganization(Seed.Redwood);
        Assert.Equal((1, 1), (await db.Projects.CountAsync(), await db.Customers.CountAsync()));
        Assert.Null(await db.Projects.SingleOrDefaultAsync(p => p.Id == Seed.StoreRefresh));
    }

    [Fact]
    public async Task A_person_in_two_organizations_gets_only_the_one_they_have_open()
    {
        await using var db = Db();
        foreach (var open in new[] { Seed.Northpine, Seed.Redwood })
        {
            _user.UseOrganization(open);
            var mine = await db.Memberships.Where(m => m.User.Email == ApiFixture.Person("alex").Email).Select(m => m.OrganizationId).ToListAsync();
            Assert.Equal([open], mine);
        }
    }

    [Fact]
    public async Task Outside_an_organization_there_are_no_rows()
    {
        await using var db = Db();
        Assert.Equal((0, 0, 0), (await db.Projects.CountAsync(), await db.Memberships.CountAsync(), await db.Customers.CountAsync()));
    }

    [Fact]
    public void Every_organization_table_is_filtered()
    {
        using var db = Db();
        var tables = db.Model.GetEntityTypes().Where(t => t.FindProperty("OrganizationId") is not null).ToList();
        Assert.Equal(11, tables.Count);
        Assert.All(tables, t => Assert.NotEmpty(t.GetDeclaredQueryFilters()));
    }
}
