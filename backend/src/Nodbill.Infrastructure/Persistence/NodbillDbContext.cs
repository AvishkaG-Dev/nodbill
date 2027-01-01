using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Common;
using Nodbill.Domain.Customers;
using Nodbill.Domain.Invoicing;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;
using Nodbill.Domain.Users;
using Npgsql;

namespace Nodbill.Infrastructure.Persistence;

/// <param name="user">
/// The API always passes it, and every query is then limited to the open organization.
/// Only migrations, commands and tests leave it out: they use the owner connection and see every organization.
/// </param>
public partial class NodbillDbContext(DbContextOptions<NodbillDbContext> options, UserContext? user = null) : DbContext(options), INodbillDb
{
    private bool SeesEveryOrganization => user is null;
    private Guid? CurrentOrganizationId => user?.FilterOrganizationId;

    public DbSet<User> Users => Set<User>();
    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectAccess> ProjectAccess => Set<ProjectAccess>();
    public DbSet<ChangeRequest> ChangeRequests => Set<ChangeRequest>();
    public DbSet<RequestFile> RequestFiles => Set<RequestFile>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteDraft> QuoteDrafts => Set<QuoteDraft>();
    public DbSet<QuoteDecision> QuoteDecisions => Set<QuoteDecision>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<InvoiceRecord> InvoiceRecords => Set<InvoiceRecord>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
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

    // A database function, because the normal rules show a customer no entries at all.
    public async Task<decimal?> SharedHoursAsync(Guid projectId, CancellationToken ct) =>
        (await Database.SqlQuery<decimal?>($"SELECT shared_hours({projectId}) AS \"Value\"").ToListAsync(ct)).Single();

    // A database function, because the normal rules show each person only their own messages.
    public async Task<List<OutboxMessage>> ClaimOutboxAsync(int count, DateTimeOffset now, CancellationToken ct)
    {
        var claimed = await OutboxMessages.FromSql($"SELECT * FROM claim_outbox({count}, {now})").IgnoreQueryFilters().AsNoTracking().ToListAsync(ct);
        // UPDATE returns rows in any order. People should read "sent" before "approved".
        return [.. claimed.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)];
    }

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

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<Role>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<RequestStatus>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<DecisionOutcome>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<RequestSource>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.ApplyConfigurationsFromAssembly(typeof(NodbillDbContext).Assembly);
        foreach (var entity in model.Model.GetEntityTypes().ToList())
        {
            entity.SetTableName(Snake(entity.GetTableName()!));
            foreach (var property in entity.GetProperties()) property.SetColumnName(Snake(property.Name));
            // The global filter. It finds the tables itself, so a new one cannot be forgotten.
            if (entity.FindProperty(OrganizationKey) is not null)
                FilterMethod.MakeGenericMethod(entity.ClrType).Invoke(this, [model]);
        }
    }

    private const string OrganizationKey = "OrganizationId";
    private static readonly MethodInfo FilterMethod = typeof(NodbillDbContext).GetMethod(nameof(FilterByOrganization), BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Outside an organization this returns nothing. To read across organizations on purpose, use IgnoreQueryFilters.</summary>
    private void FilterByOrganization<T>(ModelBuilder model) where T : class =>
        model.Entity<T>().HasQueryFilter(e => SeesEveryOrganization || EF.Property<Guid>(e, OrganizationKey) == CurrentOrganizationId);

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
