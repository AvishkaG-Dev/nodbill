using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nodbill.Domain.Common;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;
using Nodbill.Domain.Users;

namespace Nodbill.Infrastructure.Persistence.Configurations;

internal class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> e)
    {
        e.Property(x => x.Title).HasMaxLength(200);
        e.Property(x => x.Included).HasMaxLength(4000);
        e.Property(x => x.NotIncluded).HasMaxLength(4000);
        e.Property(x => x.Currency).HasMaxLength(3);
        e.Property(x => x.Hours).HasPrecision(8, 2);
        e.Property(x => x.HourlyRate).HasPrecision(12, 2);
        e.Property(x => x.Total).HasPrecision(12, 2);
        e.ToTable(t => t.HasCheckConstraint("ck_quotes_total", "total = round(hours * hourly_rate, 2) AND total > 0 AND added_working_days >= 0"));
        e.HasAlternateKey(x => new { x.OrganizationId, x.Id });
        e.HasIndex(x => new { x.RequestId, x.Version }).IsUnique();
        e.HasOne(x => x.Request).WithMany().HasForeignKey(x => new { x.OrganizationId, x.RequestId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.SentBy).WithMany().HasForeignKey(x => x.SentByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class QuoteDraftConfiguration : IEntityTypeConfiguration<QuoteDraft>
{
    public void Configure(EntityTypeBuilder<QuoteDraft> e)
    {
        e.HasKey(x => x.RequestId);
        e.Property(x => x.Included).HasMaxLength(4000);
        e.Property(x => x.NotIncluded).HasMaxLength(4000);
        e.Property(x => x.Hours).HasPrecision(8, 2);
        e.HasOne(x => x.Request).WithMany().HasForeignKey(x => new { x.OrganizationId, x.RequestId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class QuoteDecisionConfiguration : IEntityTypeConfiguration<QuoteDecision>
{
    public void Configure(EntityTypeBuilder<QuoteDecision> e)
    {
        e.Property(x => x.Comment).HasMaxLength(QuoteDecision.MaxComment);
        e.ToTable(t => t.HasCheckConstraint("ck_quote_decisions_number", "(outcome = 'Approved') = (number IS NOT NULL)"));
        // The last line of defence against a double approval, a double number or a double answer.
        e.HasIndex(x => x.QuoteId).IsUnique();
        e.HasIndex(x => new { x.ProjectId, x.Number }).IsUnique();
        e.HasIndex(x => x.RequestId).IsUnique().HasFilter("outcome = 'Approved'");
        e.HasOne(x => x.Quote).WithOne(x => x.Decision).HasForeignKey<QuoteDecision>(x => new { x.OrganizationId, x.QuoteId })
            .HasPrincipalKey<Quote>(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<ChangeRequest>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.RequestId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Project>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ProjectId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.DecidedBy).WithMany().HasForeignKey(x => x.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> e)
    {
        e.Property(x => x.Subject).HasMaxLength(600);
        e.HasIndex(x => x.NextTryAt).HasFilter("sent_at IS NULL AND given_up_at IS NULL");
        e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<ChangeRequest>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.RequestId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
