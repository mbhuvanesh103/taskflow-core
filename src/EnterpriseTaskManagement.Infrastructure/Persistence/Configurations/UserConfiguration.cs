using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the canonical <see cref="User"/> aggregate to the existing
/// <c>dbo.Users</c> table. Property names that differ from the live schema
/// (<c>CreatedAtUtc</c>/<c>ModifiedAtUtc</c>/...) are mapped explicitly so the
/// application and the database agree without renaming columns.
/// </summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedOnAdd();

        // Guid persisted as the 32-character "N" string used by the original
        // database schema and by every API contract.
        builder.Property(user => user.PublicId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("PublicId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(user => user.PublicId).IsUnique();

        builder.OwnsOne(user => user.Name, name =>
        {
            name.Property(part => part.FirstName).HasColumnName("FirstName").HasMaxLength(100).IsRequired();
            name.Property(part => part.LastName).HasColumnName("LastName").HasMaxLength(100).IsRequired();
        });
        builder.Navigation(user => user.Name).IsRequired();

        builder.OwnsOne(user => user.Email, email =>
        {
            email.Property(value => value.Value).HasColumnName("Email").HasMaxLength(255).IsRequired();
            email.HasIndex(value => value.Value).IsUnique();
        });
        builder.Navigation(user => user.Email).IsRequired();

        builder.OwnsOne(user => user.EmployeeCode, code =>
        {
            code.Property(value => value.Value).HasColumnName("EmployeeCode").HasMaxLength(20).IsRequired();
            code.HasIndex(value => value.Value).IsUnique();
        });
        builder.Navigation(user => user.EmployeeCode).IsRequired();

        // Department is referenced by its externally visible PublicId.
        builder.Property(user => user.DepartmentId)
            .HasConversion(id => id.ToString("N"), value => Guid.ParseExact(value, "N"))
            .HasColumnName("DepartmentId")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(user => user.DepartmentId)
            .HasPrincipalKey(department => department.PublicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(user => user.DepartmentId);

        builder.Property(user => user.IsActive).IsRequired();

        builder.Property(user => user.Role)
            .HasConversion<string>()
            .HasColumnName("Role")
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(UserRole.Employee);

        builder.Property(user => user.PasswordHash)
            .HasColumnName("PasswordHash")
            .HasMaxLength(500);

        builder.Ignore(user => user.HasPassword);

        // Live audit column names.
        builder.Property(user => user.CreatedAtUtc).HasColumnName("CreatedAt").IsRequired();
        builder.Property(user => user.CreatedBy).HasColumnName("CreatedBy").IsRequired();
        builder.Property(user => user.ModifiedAtUtc).HasColumnName("UpdatedAt");
        builder.Property(user => user.ModifiedBy).HasColumnName("UpdatedBy");

        builder.Property(user => user.IsDeleted).HasColumnName("IsDeleted").IsRequired();
        builder.Property(user => user.DeletedAtUtc).HasColumnName("DeletedAt");
        builder.Property(user => user.DeletedBy).HasColumnName("DeletedBy");
        builder.HasQueryFilter(user => !user.IsDeleted);

        builder.Property(user => user.Version)
            .HasColumnName("Version")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Ignore(user => user.DomainEvents);
        builder.Ignore(user => user.IsTransient);
    }
}
