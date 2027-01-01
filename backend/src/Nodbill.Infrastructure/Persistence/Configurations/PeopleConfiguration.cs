using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Users;

namespace Nodbill.Infrastructure.Persistence.Configurations;

// Every link inside an organization includes the organization ID, so a row can never point into another organization.

internal class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> e)
    {
        e.Property(x => x.DisplayName).HasMaxLength(200);
        e.Property(x => x.Email).HasMaxLength(320);
    }
}

internal class ExternalIdentityConfiguration : IEntityTypeConfiguration<ExternalIdentity>
{
    public void Configure(EntityTypeBuilder<ExternalIdentity> e) => e.HasIndex(x => new { x.TenantId, x.ObjectId }).IsUnique();
}

internal class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> e)
    {
        e.Property(x => x.Name).HasMaxLength(200);
        e.HasIndex(x => x.CreatedByUserId).IsUnique();
        e.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    internal const string CustomerRule = "(role IN ('CustomerApprover','CustomerMember')) = (customer_id IS NOT NULL)";

    public void Configure(EntityTypeBuilder<Membership> e)
    {
        e.HasAlternateKey(x => new { x.OrganizationId, x.Id });
        e.HasIndex(x => new { x.OrganizationId, x.UserId }).IsUnique();
        e.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => new { x.OrganizationId, x.CustomerId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.ToTable(t => t.HasCheckConstraint("ck_memberships_customer", CustomerRule));
    }
}

internal class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> e)
    {
        e.Property(x => x.Email).HasMaxLength(320);
        e.HasIndex(x => x.SecretHash).IsUnique();
        e.HasAlternateKey(x => new { x.OrganizationId, x.Id });
        e.HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.InvitedBy).WithMany().HasForeignKey(x => x.InvitedByUserId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => new { x.OrganizationId, x.CustomerId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Projects).WithOne().HasForeignKey(x => new { x.OrganizationId, x.InvitationId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id });
        e.ToTable(t => t.HasCheckConstraint("ck_invitations_customer", MembershipConfiguration.CustomerRule));
    }
}

internal class InvitationProjectConfiguration : IEntityTypeConfiguration<InvitationProject>
{
    public void Configure(EntityTypeBuilder<InvitationProject> e)
    {
        e.ToTable("invitation_projects");
        e.HasKey(x => new { x.InvitationId, x.ProjectId });
        e.HasOne<Project>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.ProjectId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
