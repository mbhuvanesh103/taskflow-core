using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the <see cref="TaskItem"/> aggregate to a new <c>dbo.Tasks</c> table.
/// Internal identity stays a bigint; project and assignee references use the
/// externally visible public ids, exactly like the API contracts.
/// </summary>
public sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks");

        builder.HasKey(task => task.Id);
        builder.Property(task => task.Id).ValueGeneratedOnAdd();

        builder.Property(task => task.PublicId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("PublicId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasAlternateKey(task => task.PublicId);

        builder.Property(task => task.Title)
            .HasMaxLength(TaskItem.MaxTitleLength)
            .IsRequired();

        builder.Property(task => task.Description)
            .HasMaxLength(TaskItem.MaxDescriptionLength);

        // Project is referenced by its externally visible PublicId.
        builder.Property(task => task.ProjectId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("ProjectId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(task => task.ProjectId)
            .HasPrincipalKey(project => project.PublicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(task => task.ProjectId);

        // Assignee is a user public id. It stays a plain nullable reference so
        // the existing Users schema does not need a redundant alternate key; the
        // application validates the user before persisting.
        builder.Property(task => task.AssignedUserId)
            .HasConversion(
                id => id.HasValue ? id.Value.ToString("N") : null,
                value => value == null ? (Guid?)null : Guid.ParseExact(value, "N"))
            .HasColumnName("AssignedUserId")
            .HasMaxLength(32);

        builder.HasIndex(task => task.AssignedUserId);

        builder.Property(task => task.Priority)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(task => task.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(task => task.DueDateUtc);
        builder.Property(task => task.CompletedAtUtc);

        // Live audit column names, matching Users/Departments.
        builder.Property(task => task.CreatedAtUtc).HasColumnName("CreatedAt").IsRequired();
        builder.Property(task => task.CreatedBy).HasColumnName("CreatedBy").IsRequired();
        builder.Property(task => task.ModifiedAtUtc).HasColumnName("UpdatedAt");
        builder.Property(task => task.ModifiedBy).HasColumnName("UpdatedBy");

        builder.Property(task => task.IsDeleted).HasColumnName("IsDeleted").IsRequired();
        builder.Property(task => task.DeletedAtUtc).HasColumnName("DeletedAt");
        builder.Property(task => task.DeletedBy).HasColumnName("DeletedBy");
        builder.HasQueryFilter(task => !task.IsDeleted);

        builder.Property(task => task.Version)
            .HasColumnName("Version")
            .IsRowVersion();

        builder.Ignore(task => task.IsOpen);
        builder.Ignore(task => task.IsAssigned);
        builder.Ignore(task => task.DomainEvents);
        builder.Ignore(task => task.IsTransient);
    }
}
