using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nodbill.Domain.Requests;

namespace Nodbill.Infrastructure.Persistence.Configurations;

internal class ChangeRequestConfiguration : IEntityTypeConfiguration<ChangeRequest>
{
    public void Configure(EntityTypeBuilder<ChangeRequest> e)
    {
        e.ToTable("ChangeRequests");
        e.Property(x => x.Title).HasMaxLength(200);
        e.Property(x => x.Details).HasMaxLength(8000);
        e.HasAlternateKey(x => new { x.OrganizationId, x.Id });
        e.HasIndex(x => new { x.OrganizationId, x.ProjectId, x.CreatedAt });
        e.HasOne(x => x.Project).WithMany().HasForeignKey(x => new { x.OrganizationId, x.ProjectId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class RequestFileConfiguration : IEntityTypeConfiguration<RequestFile>
{
    public void Configure(EntityTypeBuilder<RequestFile> e)
    {
        e.ToTable("RequestFiles");
        e.Property(x => x.Name).HasMaxLength(200);
        e.Property(x => x.ContentType).HasMaxLength(100);
        e.HasOne(x => x.Request).WithMany().HasForeignKey(x => new { x.OrganizationId, x.RequestId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.AddedBy).WithMany().HasForeignKey(x => x.AddedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
