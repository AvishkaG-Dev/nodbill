using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nodbill.Domain.Invoicing;
using Nodbill.Domain.Users;

namespace Nodbill.Infrastructure.Persistence.Configurations;

internal class InvoiceRecordConfiguration : IEntityTypeConfiguration<InvoiceRecord>
{
    public void Configure(EntityTypeBuilder<InvoiceRecord> e)
    {
        e.Property(x => x.Number).HasMaxLength(InvoiceRecord.MaxNumber);
        // The same work can never be counted as invoiced twice.
        e.HasIndex(x => x.RequestId).IsUnique().HasFilter("removed_at IS NULL");
        e.HasOne(x => x.Request).WithMany().HasForeignKey(x => new { x.OrganizationId, x.RequestId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.RecordedBy).WithMany().HasForeignKey(x => x.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<User>().WithMany().HasForeignKey(x => x.RemovedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
