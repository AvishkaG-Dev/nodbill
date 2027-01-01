using Microsoft.EntityFrameworkCore;
using Nodbill.Domain.Common;
using Nodbill.Domain.Customers;
using Nodbill.Domain.Invoicing;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;
using Nodbill.Domain.Users;

namespace Nodbill.Application.Abstractions.Persistence;

public interface INodbillDb
{
    DbSet<User> Users { get; }
    DbSet<ExternalIdentity> ExternalIdentities { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Membership> Memberships { get; }
    DbSet<Project> Projects { get; }
    DbSet<ProjectAccess> ProjectAccess { get; }
    DbSet<ChangeRequest> ChangeRequests { get; }
    DbSet<RequestFile> RequestFiles { get; }
    DbSet<Quote> Quotes { get; }
    DbSet<QuoteDraft> QuoteDrafts { get; }
    DbSet<QuoteDecision> QuoteDecisions { get; }
    DbSet<ProjectTask> Tasks { get; }
    DbSet<TimeEntry> TimeEntries { get; }
    DbSet<InvoiceRecord> InvoiceRecords { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
    DbSet<Invitation> Invitations { get; }
    DbSet<AuditEvent> AuditEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);

    /// <summary>Saves and commits only when the work succeeds. An error result or exception rolls everything back.</summary>
    Task<Common.Result<T>> InTransactionAsync<T>(Func<Task<Common.Result<T>>> work, CancellationToken ct);

    /// <summary>Makes people changes in one organization wait for each other. Use inside a transaction.</summary>
    Task LockOrganizationAsync(Guid organizationId, CancellationToken ct);

    /// <summary>Invitations of one organization, locked so that one cannot be used twice. Use inside a transaction.</summary>
    IQueryable<Invitation> LockedInvitations(Guid organizationId);

    /// <summary>The used hours of a project that shares them with its customer, without the people. Empty when it does not.</summary>
    Task<decimal?> SharedHoursAsync(Guid projectId, CancellationToken ct);

    /// <summary>Takes waiting emails of every organization. Another server cannot take the same ones for five minutes.</summary>
    Task<List<OutboxMessage>> ClaimOutboxAsync(int count, DateTimeOffset now, CancellationToken ct);

    /// <summary>Adds a new person, or returns false if another request added the same identity first.</summary>
    Task<bool> TryAddIdentityAsync(ExternalIdentity identity, CancellationToken ct);

    /// <summary>Saves a new organization and everything added with it, or returns false if its creator already has one.</summary>
    Task<bool> TryAddOrganizationAsync(Organization organization, CancellationToken ct);
}
