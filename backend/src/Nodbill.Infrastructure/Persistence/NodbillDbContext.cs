using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Common;
using Nodbill.Domain.Common;
using Nodbill.Domain.Customers;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Users;
using Npgsql;

namespace Nodbill.Infrastructure.Persistence;

public partial class NodbillDbContext(DbContextOptions<NodbillDbContext> options) : DbContext(options), INodbillDb
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectAccess> ProjectAccess => Set<ProjectAccess>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    public async Task<Result<T>> InTransactionAsync<T>(Func<Task<Result<T>>> work, CancellationToken ct)
    {
        await using var transaction = await Database.BeginTransactionAsync(ct);
        var result = await work();
        if (result.Error is not null)
        {
            ChangeTracker.Clear();
            return result; // Disposing the transaction rolls it back.
        }
        await SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    public Task LockOrganizationAsync(Guid organizationId, CancellationToken ct) =>
        Database.ExecuteSqlAsync($"SELECT 1 FROM organizations WHERE id = {organizationId} FOR UPDATE", ct);

    public IQueryable<Invitation> LockedInvitations(Guid organizationId) =>
        Invitations.FromSql($"SELECT * FROM invitations WHERE organization_id = {organizationId} FOR UPDATE");

    public Task<bool> TryAddIdentityAsync(ExternalIdentity identity, CancellationToken ct)
    {
        ExternalIdentities.Add(identity);
        return TrySaveAsync(ct);
    }

    public Task<bool> TryAddOrganizationAsync(Organization organization, CancellationToken ct)
    {
        Organizations.Add(organization);
        return TrySaveAsync(ct);
    }

    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            ChangeTracker.Clear();
            return false;
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
        builder.Properties<Role>().HaveConversion<string>().HaveMaxLength(30);

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.ApplyConfigurationsFromAssembly(typeof(NodbillDbContext).Assembly);
        foreach (var entity in model.Model.GetEntityTypes())
        {
            entity.SetTableName(Snake(entity.GetTableName()!));
            foreach (var property in entity.GetProperties()) property.SetColumnName(Snake(property.Name));
        }
    }

    private static string Snake(string name) => WordStart().Replace(name, "_$0").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])[A-Z]")]
    private static partial Regex WordStart();
}

/// <summary>Used only by the dotnet-ef tool when it writes migrations. It never connects.</summary>
public class DesignTimeDbContext : IDesignTimeDbContextFactory<NodbillDbContext>
{
    public NodbillDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<NodbillDbContext>().UseNpgsql("Host=unused").Options);
}
