using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nodbill.Domain.Quotes;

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
