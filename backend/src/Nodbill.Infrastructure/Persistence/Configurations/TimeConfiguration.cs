using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Users;

namespace Nodbill.Infrastructure.Persistence.Configurations;

internal class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> e)
    {
        e.Property(x => x.Title).HasMaxLength(200);
        e.Property(x => x.PlannedHours).HasPrecision(8, 2);
        e.ToTable(t => t.HasCheckConstraint("ck_tasks_planned_hours", "planned_hours > 0"));
        e.HasAlternateKey(x => new { x.OrganizationId, x.Id });
        e.HasOne(x => x.Project).WithMany().HasForeignKey(x => new { x.OrganizationId, x.ProjectId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => new { x.OrganizationId, x.AssigneeId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    public void Configure(EntityTypeBuilder<TimeEntry> e)
    {
        e.Property(x => x.Hours).HasPrecision(4, 2);
        e.Property(x => x.Note).HasMaxLength(TimeEntry.MaxNote);
        e.ToTable(t => t.HasCheckConstraint("ck_time_entries_hours", "hours > 0 AND hours <= 24"));
        e.ToTable(t => t.HasCheckConstraint("ck_time_entries_work", "(task_id IS NULL) <> (request_id IS NULL)"));
        e.HasOne(x => x.Project).WithMany().HasForeignKey(x => new { x.OrganizationId, x.ProjectId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Task).WithMany().HasForeignKey(x => new { x.OrganizationId, x.TaskId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Request).WithMany().HasForeignKey(x => new { x.OrganizationId, x.RequestId })
            .HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<User>().WithMany().HasForeignKey(x => x.RemovedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
