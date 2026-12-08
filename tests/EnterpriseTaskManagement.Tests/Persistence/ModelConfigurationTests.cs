using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EnterpriseTaskManagement.Tests.Persistence;

/// <summary>
/// Guards the persistence contract that the live, pre-existing database depends
/// on: canonical CLR types, current column names, the Guid-as-32-character
/// PublicId conversion, uniqueness, the Department public-id foreign key, soft
/// delete filters and the concurrency token. Building the model does not open a
/// connection, so these tests are fast and database-free.
/// </summary>
public sealed class ModelConfigurationTests
{
    private static ApplicationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=TaskFlowModelTests;Trusted_Connection=True;")
            .Options);

    private static string ColumnName(IProperty property, string table) =>
        property.GetColumnName(StoreObjectIdentifier.Table(table, null))!;

    [Fact]
    public void Model_MapsCanonicalAggregatesToExistingTables()
    {
        using ApplicationDbContext context = CreateContext();

        Assert.Equal("Users", context.Model.FindEntityType(typeof(User))!.GetTableName());
        Assert.Equal("Departments", context.Model.FindEntityType(typeof(Department))!.GetTableName());
    }

    [Fact]
    public void Model_PersistsPublicIdsAs32CharacterGuids()
    {
        using ApplicationDbContext context = CreateContext();
        Guid publicId = Guid.NewGuid();

        IEntityType user = context.Model.FindEntityType(typeof(User))!;
        IEntityType department = context.Model.FindEntityType(typeof(Department))!;

        IProperty userPublicId = user.FindProperty(nameof(User.PublicId))!;
        IProperty departmentPublicId = department.FindProperty(nameof(Department.PublicId))!;

        Assert.Equal("PublicId", ColumnName(userPublicId, "Users"));
        Assert.Equal(32, userPublicId.GetMaxLength());
        Assert.Equal(publicId.ToString("N"), userPublicId.GetValueConverter()!.ConvertToProvider(publicId));

        Assert.Equal("PublicId", ColumnName(departmentPublicId, "Departments"));
        Assert.Equal(32, departmentPublicId.GetMaxLength());
        Assert.Equal(publicId.ToString("N"), departmentPublicId.GetValueConverter()!.ConvertToProvider(publicId));
    }

    [Fact]
    public void Model_MapsDepartmentIdToDepartmentPublicId()
    {
        using ApplicationDbContext context = CreateContext();
        Guid publicId = Guid.NewGuid();

        IEntityType user = context.Model.FindEntityType(typeof(User))!;
        IProperty departmentId = user.FindProperty(nameof(User.DepartmentId))!;

        Assert.Equal("DepartmentId", ColumnName(departmentId, "Users"));
        Assert.Equal(32, departmentId.GetMaxLength());
        Assert.False(departmentId.IsNullable);
        Assert.Equal(publicId.ToString("N"), departmentId.GetValueConverter()!.ConvertToProvider(publicId));

        IForeignKey foreignKey = user.GetForeignKeys().Single();

        Assert.Equal(typeof(Department), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(nameof(Department.PublicId), foreignKey.PrincipalKey.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void Model_DeclaresUniqueBusinessKeys()
    {
        using ApplicationDbContext context = CreateContext();

        IEntityType user = context.Model.FindEntityType(typeof(User))!;
        IEntityType department = context.Model.FindEntityType(typeof(Department))!;

        IIndex publicIdIndex = user.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(User.PublicId));
        Assert.True(publicIdIndex.IsUnique);

        IIndex departmentIdIndex = user.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(User.DepartmentId));
        Assert.False(departmentIdIndex.IsUnique);

        foreach (string navigation in new[] { nameof(User.Email), nameof(User.EmployeeCode) })
        {
            IEntityType owned = user.FindNavigation(navigation)!.TargetEntityType;
            IIndex index = owned.GetIndexes()
                .Single(candidate => candidate.Properties.Single().Name == "Value");
            Assert.True(index.IsUnique);
        }

        IIndex codeIndex = department.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(Department.Code));
        Assert.True(codeIndex.IsUnique);

        Assert.Contains(
            department.GetKeys(),
            key => !key.IsPrimaryKey()
                && key.Properties.Single().Name == nameof(Department.PublicId));
    }

    [Fact]
    public void Model_StoresRoleAsStringAndPasswordHashIsOptional()
    {
        using ApplicationDbContext context = CreateContext();
        IEntityType user = context.Model.FindEntityType(typeof(User))!;

        IProperty role = user.FindProperty(nameof(User.Role))!;
        Assert.Equal("Role", ColumnName(role, "Users"));
        Assert.Equal(20, role.GetMaxLength());
        Assert.Equal(typeof(string), role.GetProviderClrType());
        Assert.Equal("nvarchar(20)", role.GetColumnType());
        Assert.True(
            Equals(role.GetDefaultValue(), UserRole.Employee)
            || Equals(role.GetDefaultValue(), "Employee"));

        IProperty passwordHash = user.FindProperty(nameof(User.PasswordHash))!;
        Assert.Equal("PasswordHash", ColumnName(passwordHash, "Users"));
        Assert.True(passwordHash.IsNullable);
        Assert.Equal(500, passwordHash.GetMaxLength());
    }

    [Fact]
    public void Model_MapsAuditFieldsToExistingColumnNames()
    {
        using ApplicationDbContext context = CreateContext();
        IEntityType user = context.Model.FindEntityType(typeof(User))!;

        Assert.Equal("CreatedAt", ColumnName(user.FindProperty(nameof(User.CreatedAtUtc))!, "Users"));
        Assert.Equal("CreatedBy", ColumnName(user.FindProperty(nameof(User.CreatedBy))!, "Users"));
        Assert.Equal("UpdatedAt", ColumnName(user.FindProperty(nameof(User.ModifiedAtUtc))!, "Users"));
        Assert.Equal("UpdatedBy", ColumnName(user.FindProperty(nameof(User.ModifiedBy))!, "Users"));
        Assert.Equal("DeletedAt", ColumnName(user.FindProperty(nameof(User.DeletedAtUtc))!, "Users"));
        Assert.Equal("DeletedBy", ColumnName(user.FindProperty(nameof(User.DeletedBy))!, "Users"));
        Assert.Equal("IsDeleted", ColumnName(user.FindProperty(nameof(User.IsDeleted))!, "Users"));

        Assert.Equal("FirstName", ColumnName(
            user.FindNavigation(nameof(User.Name))!.TargetEntityType.FindProperty("FirstName")!,
            "Users"));
        Assert.Equal("LastName", ColumnName(
            user.FindNavigation(nameof(User.Name))!.TargetEntityType.FindProperty("LastName")!,
            "Users"));
        Assert.Equal("Email", ColumnName(
            user.FindNavigation(nameof(User.Email))!.TargetEntityType.FindProperty("Value")!,
            "Users"));
        Assert.Equal("EmployeeCode", ColumnName(
            user.FindNavigation(nameof(User.EmployeeCode))!.TargetEntityType.FindProperty("Value")!,
            "Users"));
    }

    [Fact]
    public void Model_AppliesSoftDeleteAndConcurrencyToken()
    {
        using ApplicationDbContext context = CreateContext();

        foreach (Type aggregate in new[] { typeof(User), typeof(Department), typeof(Project), typeof(TaskItem) })
        {
            IEntityType entity = context.Model.FindEntityType(aggregate)!;

            Assert.NotEmpty(entity.GetDeclaredQueryFilters());
            Assert.True(entity.FindProperty(nameof(User.Version))!.IsConcurrencyToken);
        }
    }

    [Fact]
    public void Model_MapsProjectAggregateToProjectsTable()
    {
        using ApplicationDbContext context = CreateContext();
        IEntityType project = context.Model.FindEntityType(typeof(Project))!;
        Guid publicId = Guid.NewGuid();

        Assert.Equal("Projects", project.GetTableName());
        Assert.Equal(ValueGenerated.OnAdd, project.FindProperty(nameof(Project.Id))!.ValueGenerated);
        Assert.Null(project.FindProperty(nameof(Project.IsOpen)));

        IProperty projectPublicId = project.FindProperty(nameof(Project.PublicId))!;
        Assert.Equal("PublicId", ColumnName(projectPublicId, "Projects"));
        Assert.Equal(32, projectPublicId.GetMaxLength());
        Assert.Equal(publicId.ToString("N"), projectPublicId.GetValueConverter()!.ConvertToProvider(publicId));
        Assert.Contains(
            project.GetKeys(),
            key => !key.IsPrimaryKey()
                && key.Properties.Single().Name == nameof(Project.PublicId));

        IProperty code = project.FindProperty(nameof(Project.Code))!;
        Assert.Equal(20, code.GetMaxLength());
        Assert.True(
            project.GetIndexes()
                .Single(index => index.Properties.Single().Name == nameof(Project.Code))
                .IsUnique);

        Assert.Equal(200, project.FindProperty(nameof(Project.Name))!.GetMaxLength());
        Assert.Equal(1000, project.FindProperty(nameof(Project.Description))!.GetMaxLength());

        IProperty departmentId = project.FindProperty(nameof(Project.DepartmentId))!;
        Assert.Equal("DepartmentId", ColumnName(departmentId, "Projects"));
        Assert.Equal(32, departmentId.GetMaxLength());
        Assert.Equal(publicId.ToString("N"), departmentId.GetValueConverter()!.ConvertToProvider(publicId));

        IForeignKey departmentForeignKey = project.GetForeignKeys().Single();
        Assert.Equal(typeof(Department), departmentForeignKey.PrincipalEntityType.ClrType);
        Assert.Equal(nameof(Department.PublicId), departmentForeignKey.PrincipalKey.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, departmentForeignKey.DeleteBehavior);

        IProperty managerId = project.FindProperty(nameof(Project.ManagerId))!;
        Assert.Equal("ManagerId", ColumnName(managerId, "Projects"));
        Assert.Equal(32, managerId.GetMaxLength());
        Assert.Equal(publicId.ToString("N"), managerId.GetValueConverter()!.ConvertToProvider(publicId));

        IProperty status = project.FindProperty(nameof(Project.Status))!;
        Assert.Equal(typeof(string), status.GetProviderClrType());
        Assert.Equal("nvarchar(20)", status.GetColumnType());
        Assert.Equal(20, status.GetMaxLength());

        Assert.Equal("CreatedAt", ColumnName(project.FindProperty(nameof(Project.CreatedAtUtc))!, "Projects"));
        Assert.Equal("CreatedBy", ColumnName(project.FindProperty(nameof(Project.CreatedBy))!, "Projects"));
        Assert.Equal("UpdatedAt", ColumnName(project.FindProperty(nameof(Project.ModifiedAtUtc))!, "Projects"));
        Assert.Equal("UpdatedBy", ColumnName(project.FindProperty(nameof(Project.ModifiedBy))!, "Projects"));
        Assert.Equal("DeletedAt", ColumnName(project.FindProperty(nameof(Project.DeletedAtUtc))!, "Projects"));
        Assert.Equal("DeletedBy", ColumnName(project.FindProperty(nameof(Project.DeletedBy))!, "Projects"));
        Assert.Equal("IsDeleted", ColumnName(project.FindProperty(nameof(Project.IsDeleted))!, "Projects"));
    }

    [Fact]
    public void Model_MapsTaskAggregateToTasksTable()
    {
        using ApplicationDbContext context = CreateContext();
        IEntityType task = context.Model.FindEntityType(typeof(TaskItem))!;
        Guid publicId = Guid.NewGuid();

        Assert.Equal("Tasks", task.GetTableName());
        Assert.Equal(ValueGenerated.OnAdd, task.FindProperty(nameof(TaskItem.Id))!.ValueGenerated);
        Assert.Null(task.FindProperty(nameof(TaskItem.IsOpen)));
        Assert.Null(task.FindProperty(nameof(TaskItem.IsAssigned)));

        IProperty taskPublicId = task.FindProperty(nameof(TaskItem.PublicId))!;
        Assert.Equal("PublicId", ColumnName(taskPublicId, "Tasks"));
        Assert.Equal(32, taskPublicId.GetMaxLength());
        Assert.Equal(publicId.ToString("N"), taskPublicId.GetValueConverter()!.ConvertToProvider(publicId));
        Assert.Contains(
            task.GetKeys(),
            key => !key.IsPrimaryKey()
                && key.Properties.Single().Name == nameof(TaskItem.PublicId));

        Assert.Equal(200, task.FindProperty(nameof(TaskItem.Title))!.GetMaxLength());
        Assert.Equal(2000, task.FindProperty(nameof(TaskItem.Description))!.GetMaxLength());

        IProperty projectId = task.FindProperty(nameof(TaskItem.ProjectId))!;
        Assert.Equal("ProjectId", ColumnName(projectId, "Tasks"));
        Assert.Equal(32, projectId.GetMaxLength());
        Assert.Equal(publicId.ToString("N"), projectId.GetValueConverter()!.ConvertToProvider(publicId));

        IForeignKey projectForeignKey = task.GetForeignKeys().Single();
        Assert.Equal(typeof(Project), projectForeignKey.PrincipalEntityType.ClrType);
        Assert.Equal(nameof(Project.PublicId), projectForeignKey.PrincipalKey.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, projectForeignKey.DeleteBehavior);

        IProperty assignee = task.FindProperty(nameof(TaskItem.AssignedUserId))!;
        Assert.Equal("AssignedUserId", ColumnName(assignee, "Tasks"));
        Assert.Equal(32, assignee.GetMaxLength());
        Assert.True(assignee.IsNullable);
        Assert.Null(assignee.GetValueConverter()!.ConvertToProvider(null));
        Assert.Equal(
            publicId.ToString("N"),
            assignee.GetValueConverter()!.ConvertToProvider((Guid?)publicId));

        foreach (string enumProperty in new[] { nameof(TaskItem.Priority), nameof(TaskItem.Status) })
        {
            IProperty property = task.FindProperty(enumProperty)!;

            Assert.Equal(typeof(string), property.GetProviderClrType());
            Assert.Equal("nvarchar(20)", property.GetColumnType());
            Assert.Equal(20, property.GetMaxLength());
        }

        Assert.Equal("CreatedAt", ColumnName(task.FindProperty(nameof(TaskItem.CreatedAtUtc))!, "Tasks"));
        Assert.Equal("CreatedBy", ColumnName(task.FindProperty(nameof(TaskItem.CreatedBy))!, "Tasks"));
        Assert.Equal("UpdatedAt", ColumnName(task.FindProperty(nameof(TaskItem.ModifiedAtUtc))!, "Tasks"));
        Assert.Equal("UpdatedBy", ColumnName(task.FindProperty(nameof(TaskItem.ModifiedBy))!, "Tasks"));
        Assert.Equal("DeletedAt", ColumnName(task.FindProperty(nameof(TaskItem.DeletedAtUtc))!, "Tasks"));
        Assert.Equal("DeletedBy", ColumnName(task.FindProperty(nameof(TaskItem.DeletedBy))!, "Tasks"));
        Assert.Equal("IsDeleted", ColumnName(task.FindProperty(nameof(TaskItem.IsDeleted))!, "Tasks"));
    }
}
