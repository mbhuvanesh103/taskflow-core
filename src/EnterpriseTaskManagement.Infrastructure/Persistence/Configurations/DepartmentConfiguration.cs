using EnterpriseTaskManagement.Domain.Entities.Departments;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the canonical <see cref="Department"/> aggregate to <c>dbo.Departments</c>.
/// <c>PublicId</c> is an alternate key because users reference it.
/// </summary>
public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");

        builder.HasKey(department => department.Id);
        builder.Property(department => department.Id).ValueGeneratedOnAdd();

        builder.Property(department => department.PublicId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("PublicId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasAlternateKey(department => department.PublicId);

        builder.Property(department => department.Name)
            .HasMaxLength(Department.MaxNameLength)
            .IsRequired();

        builder.Property(department => department.Code)
            .HasMaxLength(Department.MaxCodeLength)
            .IsRequired();

        builder.HasIndex(department => department.Code).IsUnique();

        builder.Property(department => department.Description)
            .HasMaxLength(Department.MaxDescriptionLength);

        builder.Property(department => department.IsActive).IsRequired();

        // Live audit column names.
        builder.Property(department => department.CreatedAtUtc).HasColumnName("CreatedAt").IsRequired();
        builder.Property(department => department.CreatedBy).HasColumnName("CreatedBy").IsRequired();
        builder.Property(department => department.ModifiedAtUtc).HasColumnName("UpdatedAt");
        builder.Property(department => department.ModifiedBy).HasColumnName("UpdatedBy");

        builder.Property(department => department.IsDeleted).HasColumnName("IsDeleted").IsRequired();
        builder.Property(department => department.DeletedAtUtc).HasColumnName("DeletedAt");
        builder.Property(department => department.DeletedBy).HasColumnName("DeletedBy");
        builder.HasQueryFilter(department => !department.IsDeleted);

        builder.Property(department => department.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Ignore(department => department.DomainEvents);
        builder.Ignore(department => department.IsTransient);
    }
}
