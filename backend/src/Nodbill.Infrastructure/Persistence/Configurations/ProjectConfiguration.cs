using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nodbill.Domain.Common;
using Nodbill.Domain.Customers;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Infrastructure.Persistence.Configurations;

internal class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> e)
    {
        e.Property(x => x.Name).HasMaxLength(200);
        e.Property(x => x.ContactName).HasMaxLength(200);
        e.Property(x => x.ContactEmail).HasMaxLength(320);
        e.HasAlternateKey(x => new { x.OrganizationId, x.Id });
        e.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> e)
    {
        e.Property(x => x.Name).HasMaxLength(200);
        e.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("USD");
        e.Property(x => x.HourlyRate).HasPrecision(12, 2);
        e.Property(x => x.AgreedPrice).HasPrecision(12, 2);
        e.Property(x => x.PlannedHours).HasPrecision(8, 2);
        e.Property(x => x.AgreedScope).HasMaxLength(4000).HasDefaultValue("");
        e.HasAlternateKey(x => new { x.OrganizationId, x.Id });
        e.ToTable(t => t.HasCheckConstraint("ck_projects_amounts", "hourly_rate >= 0 AND agreed_price >= 0 AND planned_hours >= 0"));
        e.ToTable(t => t.HasCheckConstraint("ck_projects_dates", "due_date >= start_date"));
        e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => new { x.OrganizationId, x.CustomerId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class ProjectAccessConfiguration : IEntityTypeConfiguration<ProjectAccess>
{
    public void Configure(EntityTypeBuilder<ProjectAccess> e)
    {
        e.HasKey(x => new { x.ProjectId, x.MembershipId });
        e.HasOne(x => x.Project).WithMany().HasForeignKey(x => new { x.OrganizationId, x.ProjectId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Membership).WithMany().HasForeignKey(x => new { x.OrganizationId, x.MembershipId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> e)
    {
        e.Property(x => x.Action).HasMaxLength(60);
        e.Property(x => x.Detail).HasMaxLength(500);
        e.HasIndex(x => new { x.OrganizationId, x.OccurredAt });
        e.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
