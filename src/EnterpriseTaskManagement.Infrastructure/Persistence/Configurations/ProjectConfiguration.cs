using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the <see cref="Project"/> aggregate to a new <c>dbo.Projects</c> table.
/// Internal identity stays a bigint; the API identity is the 32-character
/// <c>PublicId</c>, which is also the target of <c>Tasks.ProjectId</c>.
/// </summary>
public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");

        builder.HasKey(project => project.Id);
        builder.Property(project => project.Id).ValueGeneratedOnAdd();

        builder.Property(project => project.PublicId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("PublicId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasAlternateKey(project => project.PublicId);

        builder.Property(project => project.Name)
            .HasMaxLength(Project.MaxNameLength)
            .IsRequired();

        builder.Property(project => project.Code)
            .HasMaxLength(Project.MaxCodeLength)
            .IsRequired();

        builder.HasIndex(project => project.Code).IsUnique();

        builder.Property(project => project.Description)
            .HasMaxLength(Project.MaxDescriptionLength);

        // Department is referenced by its externally visible PublicId.
        builder.Property(project => project.DepartmentId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("DepartmentId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(project => project.DepartmentId)
            .HasPrincipalKey(department => department.PublicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(project => project.DepartmentId);

        // The manager is a user public id. It is a plain reference (no FK) so the
        // existing Users schema does not need a redundant alternate key; the
        // application validates the user before persisting.
        builder.Property(project => project.ManagerId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("ManagerId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(project => project.ManagerId);

        builder.Property(project => project.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(project => project.StartDateUtc).IsRequired();
        builder.Property(project => project.TargetEndDateUtc);

        // Live audit column names, matching Users/Departments.
        builder.Property(project => project.CreatedAtUtc).HasColumnName("CreatedAt").IsRequired();
        builder.Property(project => project.CreatedBy).HasColumnName("CreatedBy").IsRequired();
        builder.Property(project => project.ModifiedAtUtc).HasColumnName("UpdatedAt");
        builder.Property(project => project.ModifiedBy).HasColumnName("UpdatedBy");

        builder.Property(project => project.IsDeleted).HasColumnName("IsDeleted").IsRequired();
        builder.Property(project => project.DeletedAtUtc).HasColumnName("DeletedAt");
        builder.Property(project => project.DeletedBy).HasColumnName("DeletedBy");
        builder.HasQueryFilter(project => !project.IsDeleted);

        builder.Property(project => project.Version)
            .HasColumnName("Version")
            .IsRowVersion();

        builder.Ignore(project => project.IsOpen);
        builder.Ignore(project => project.DomainEvents);
        builder.Ignore(project => project.IsTransient);
    }
}
