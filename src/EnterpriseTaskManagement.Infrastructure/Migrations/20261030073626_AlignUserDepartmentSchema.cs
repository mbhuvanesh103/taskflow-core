using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <summary>
    /// Aligns the database with the canonical <c>User</c>/<c>Department</c>
    /// model without destroying existing rows.
    ///
    /// Context: the live database was created by <c>InitialCreate</c> plus three
    /// migrations that are not present in this repository
    /// (IncreasePublicIdLength, FixPublicIdLength, AddPasswordHash). The live
    /// schema therefore already has 32-character PublicIds and a PasswordHash
    /// column, while the source snapshot starts from InitialCreate. Every
    /// operation below is guarded so it is safe both for the live database and
    /// for a brand-new one.
    ///
    /// Data preservation:
    ///  * Legacy integer <c>Users.DepartmentId</c> values are orphaned (there are
    ///    no legacy departments). They are re-pointed at a deterministic
    ///    "Unassigned" placeholder department instead of being discarded.
    ///  * No table, row or column that still holds data is dropped.
    ///  * Duplicate e-mail/employee-code/code values abort the migration with a
    ///    clear error rather than deleting a row.
    /// </summary>
    public partial class AlignUserDepartmentSchema : Migration
    {
        // Deterministic public id of the placeholder department used to keep
        // orphaned legacy members valid once DepartmentId becomes a public id.
        private const string PlaceholderDepartmentPublicId = "00000000000000000000000000000001";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // -----------------------------------------------------------------
            // 1. PublicId is a Guid stored as the 32-character "N" string.
            //    Live already has 32; a fresh database starts at 26.
            // -----------------------------------------------------------------
            migrationBuilder.Sql(
                """
                IF COL_LENGTH('dbo.Users', 'PublicId') IS NOT NULL
                    ALTER TABLE dbo.Users ALTER COLUMN PublicId nvarchar(32) NOT NULL;

                IF COL_LENGTH('dbo.Departments', 'PublicId') IS NOT NULL
                    ALTER TABLE dbo.Departments ALTER COLUMN PublicId nvarchar(32) NOT NULL;
                """);

            // -----------------------------------------------------------------
            // 2. Role. Live has no column yet; a fresh database has none either.
            //    Defaulting to the least-privileged value is safe.
            // -----------------------------------------------------------------
            migrationBuilder.Sql(
                """
                IF COL_LENGTH('dbo.Users', 'Role') IS NULL
                    ALTER TABLE dbo.Users ADD Role nvarchar(20) NOT NULL
                        CONSTRAINT DF_Users_Role DEFAULT N'Employee';

                IF NOT EXISTS
                (
                    SELECT 1
                    FROM sys.default_constraints dc
                    JOIN sys.columns c
                        ON c.object_id = dc.parent_object_id
                       AND c.column_id = dc.parent_column_id
                    WHERE dc.parent_object_id = OBJECT_ID('dbo.Users')
                      AND c.name = 'Role'
                )
                    ALTER TABLE dbo.Users ADD CONSTRAINT DF_Users_Role DEFAULT N'Employee' FOR Role;
                """);

            // -----------------------------------------------------------------
            // 3. PasswordHash. The column exists on the live database (added by
            //    the missing AddPasswordHash migration) but not in the source
            //    history, so add it conditionally and widen NOT NULL to NULL:
            //    a provisioned account is allowed to have no credential.
            // -----------------------------------------------------------------
            migrationBuilder.Sql(
                """
                IF COL_LENGTH('dbo.Users', 'PasswordHash') IS NULL
                    ALTER TABLE dbo.Users ADD PasswordHash nvarchar(500) NULL;
                ELSE
                    ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(500) NULL;
                """);

            // -----------------------------------------------------------------
            // 4. Convert Users.DepartmentId from the legacy integer to the
            //    department PublicId (nvarchar(32)). All legacy references are
            //    orphaned, so they are mapped to one deterministic placeholder.
            //
            //    Each statement is its own batch on purpose: SQL Server compiles
            //    a batch before executing it, so adding a column and then
            //    updating it in the same batch fails with "Invalid column name".
            // -----------------------------------------------------------------

            // 4a. Create the deterministic placeholder department when at least
            //     one user exists. Existing departments are never touched.
            migrationBuilder.Sql(
                $"""
                DECLARE @placeholder nvarchar(32) = N'{PlaceholderDepartmentPublicId}';

                IF EXISTS (SELECT 1 FROM dbo.Users)
                   AND NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE PublicId = @placeholder)
                BEGIN
                    INSERT INTO dbo.Departments
                    (
                        Id, Name, Code, Description, IsActive, PublicId,
                        CreatedAt, CreatedBy, UpdatedAt, UpdatedBy,
                        IsDeleted, DeletedAt, DeletedBy, Version
                    )
                    VALUES
                    (
                        NEWID(), N'Unassigned', N'UNASSIGNED',
                        N'Placeholder created while migrating legacy integer department references.',
                        0, @placeholder,
                        SYSUTCDATETIME(), N'migration', NULL, NULL,
                        0, NULL, NULL, 0x
                    );
                END
                """);

            // 4b. Add the shadow column only while DepartmentId is still numeric.
            migrationBuilder.Sql(
                """
                IF EXISTS
                (
                    SELECT 1
                    FROM sys.columns c
                    JOIN sys.types ty ON ty.user_type_id = c.user_type_id
                    WHERE c.object_id = OBJECT_ID('dbo.Users')
                      AND c.name = 'DepartmentId'
                      AND ty.name IN ('int', 'bigint', 'smallint', 'tinyint')
                )
                   AND COL_LENGTH('dbo.Users', 'DepartmentId_New') IS NULL
                    ALTER TABLE dbo.Users ADD DepartmentId_New nvarchar(32) NULL;
                """);

            // 4c. Map every legacy value to the placeholder. No member is
            //     silently deleted and the original numeric value is only
            //     dropped after this copy.
            migrationBuilder.Sql(
                $"""
                DECLARE @placeholder nvarchar(32) = N'{PlaceholderDepartmentPublicId}';

                IF COL_LENGTH('dbo.Users', 'DepartmentId_New') IS NOT NULL
                    UPDATE dbo.Users SET DepartmentId_New = @placeholder;
                """);

            // 4d. Drop the legacy integer column (now fully copied).
            migrationBuilder.Sql(
                """
                IF COL_LENGTH('dbo.Users', 'DepartmentId_New') IS NOT NULL
                   AND COL_LENGTH('dbo.Users', 'DepartmentId') IS NOT NULL
                    ALTER TABLE dbo.Users DROP COLUMN DepartmentId;
                """);

            // 4e. Promote the shadow column to the canonical name.
            migrationBuilder.Sql(
                """
                IF COL_LENGTH('dbo.Users', 'DepartmentId_New') IS NOT NULL
                   AND COL_LENGTH('dbo.Users', 'DepartmentId') IS NULL
                    EXEC sp_rename 'dbo.Users.DepartmentId_New', 'DepartmentId', 'COLUMN';
                """);

            // 4f. Enforce the canonical type. On a re-run this is a no-op.
            migrationBuilder.Sql(
                """
                IF COL_LENGTH('dbo.Users', 'DepartmentId') IS NOT NULL
                    ALTER TABLE dbo.Users ALTER COLUMN DepartmentId nvarchar(32) NOT NULL;
                """);

            // 4g. Any DepartmentId that does not reference an existing
            //     department (including values left by earlier partial runs) is
            //     repointed at the placeholder rather than blocking the FK.
            migrationBuilder.Sql(
                $"""
                DECLARE @placeholder nvarchar(32) = N'{PlaceholderDepartmentPublicId}';

                IF COL_LENGTH('dbo.Users', 'DepartmentId') IS NOT NULL
                   AND EXISTS (SELECT 1 FROM dbo.Users)
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM dbo.Departments WHERE PublicId = @placeholder)
                    BEGIN
                        INSERT INTO dbo.Departments
                        (
                            Id, Name, Code, Description, IsActive, PublicId,
                            CreatedAt, CreatedBy, UpdatedAt, UpdatedBy,
                            IsDeleted, DeletedAt, DeletedBy, Version
                        )
                        VALUES
                        (
                            NEWID(), N'Unassigned', N'UNASSIGNED',
                            N'Placeholder created while migrating orphaned department references.',
                            0, @placeholder,
                            SYSUTCDATETIME(), N'migration', NULL, NULL,
                            0, NULL, NULL, 0x
                        );
                    END

                    UPDATE u
                    SET u.DepartmentId = @placeholder
                    FROM dbo.Users u
                    WHERE NOT EXISTS
                    (
                        SELECT 1
                        FROM dbo.Departments d
                        WHERE d.PublicId = u.DepartmentId
                    );
                END
                """);

            // -----------------------------------------------------------------
            // 5. Fail loudly if unique indexes cannot be created. Nothing is
            //    deleted; an operator must resolve the duplicate first.
            // -----------------------------------------------------------------
            migrationBuilder.Sql(
                """
                IF EXISTS (SELECT 1 FROM dbo.Users GROUP BY Email HAVING COUNT(*) > 1)
                    THROW 50001, 'Cannot add the unique Users.Email index: duplicate e-mail addresses exist.', 1;

                IF EXISTS (SELECT 1 FROM dbo.Users GROUP BY EmployeeCode HAVING COUNT(*) > 1)
                    THROW 50002, 'Cannot add the unique Users.EmployeeCode index: duplicate employee codes exist.', 1;

                IF EXISTS (SELECT 1 FROM dbo.Users GROUP BY PublicId HAVING COUNT(*) > 1)
                    THROW 50003, 'Cannot add the unique Users.PublicId index: duplicate public ids exist.', 1;

                IF EXISTS (SELECT 1 FROM dbo.Departments GROUP BY Code HAVING COUNT(*) > 1)
                    THROW 50004, 'Cannot add the unique Departments.Code index: duplicate codes exist.', 1;

                IF EXISTS (SELECT 1 FROM dbo.Departments GROUP BY PublicId HAVING COUNT(*) > 1)
                    THROW 50005, 'Cannot add the unique Departments.PublicId index: duplicate public ids exist.', 1;
                """);

            // -----------------------------------------------------------------
            // 6. Unique keys / indexes. All guarded, so the migration can be
            //    re-run against a partially migrated database.
            // -----------------------------------------------------------------
            migrationBuilder.Sql(
                """
                IF NOT EXISTS
                (
                    SELECT 1 FROM sys.indexes
                    WHERE object_id = OBJECT_ID('dbo.Departments')
                      AND name = 'AK_Departments_PublicId'
                )
                    ALTER TABLE dbo.Departments
                        ADD CONSTRAINT AK_Departments_PublicId UNIQUE (PublicId);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_PublicId')
                    CREATE UNIQUE INDEX IX_Users_PublicId ON dbo.Users (PublicId);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_Email')
                    CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users (Email);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_EmployeeCode')
                    CREATE UNIQUE INDEX IX_Users_EmployeeCode ON dbo.Users (EmployeeCode);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_DepartmentId')
                    CREATE INDEX IX_Users_DepartmentId ON dbo.Users (DepartmentId);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Departments') AND name = 'IX_Departments_Code')
                    CREATE UNIQUE INDEX IX_Departments_Code ON dbo.Departments (Code);
                """);

            // -----------------------------------------------------------------
            // 7. Foreign key from Users.DepartmentId to Departments.PublicId.
            // -----------------------------------------------------------------
            migrationBuilder.Sql(
                """
                IF NOT EXISTS
                (
                    SELECT 1 FROM sys.foreign_keys
                    WHERE name = 'FK_Users_Departments_DepartmentId'
                      AND parent_object_id = OBJECT_ID('dbo.Users')
                )
                    ALTER TABLE dbo.Users
                        ADD CONSTRAINT FK_Users_Departments_DepartmentId
                        FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments (PublicId)
                        ON DELETE NO ACTION;
                """);

            // -----------------------------------------------------------------
            // 8. Bootstrap: if the installation has exactly one account and no
            //    administrator at all, promote that account so the system is
            //    administrable. Existing administrators are never changed and
            //    no password or other personal data is touched.
            // -----------------------------------------------------------------
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Role = N'Admin')
                   AND (SELECT COUNT(*) FROM dbo.Users WHERE IsDeleted = 0) = 1
                    UPDATE dbo.Users SET Role = N'Admin' WHERE IsDeleted = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reverse the additive changes. This is inherently lossy for data
            // that only exists in the new shape (roles and public-id references),
            // so it is intended for development rollback only.
            migrationBuilder.Sql(
                """
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Users_Departments_DepartmentId')
                    ALTER TABLE dbo.Users DROP CONSTRAINT FK_Users_Departments_DepartmentId;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_DepartmentId')
                    DROP INDEX IX_Users_DepartmentId ON dbo.Users;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_Email')
                    DROP INDEX IX_Users_Email ON dbo.Users;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_EmployeeCode')
                    DROP INDEX IX_Users_EmployeeCode ON dbo.Users;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'IX_Users_PublicId')
                    DROP INDEX IX_Users_PublicId ON dbo.Users;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Departments') AND name = 'IX_Departments_Code')
                    DROP INDEX IX_Departments_Code ON dbo.Departments;

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Departments') AND name = 'AK_Departments_PublicId')
                    ALTER TABLE dbo.Departments DROP CONSTRAINT AK_Departments_PublicId;

                IF COL_LENGTH('dbo.Users', 'DepartmentId') IS NOT NULL
                BEGIN
                    IF COL_LENGTH('dbo.Users', 'DepartmentId_Legacy') IS NULL
                        ALTER TABLE dbo.Users ADD DepartmentId_Legacy int NULL;

                    -- Best effort: the numeric legacy identity is gone, so all
                    -- members collapse to the historical sentinel value.
                    UPDATE dbo.Users SET DepartmentId_Legacy = 1;

                    ALTER TABLE dbo.Users DROP COLUMN DepartmentId;
                    EXEC sp_rename 'dbo.Users.DepartmentId_Legacy', 'DepartmentId', 'COLUMN';
                    ALTER TABLE dbo.Users ALTER COLUMN DepartmentId int NOT NULL;
                END

                IF EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = 'DF_Users_Role')
                    ALTER TABLE dbo.Users DROP CONSTRAINT DF_Users_Role;

                IF COL_LENGTH('dbo.Users', 'Role') IS NOT NULL
                    ALTER TABLE dbo.Users DROP COLUMN Role;

                IF COL_LENGTH('dbo.Users', 'PasswordHash') IS NOT NULL
                BEGIN
                    UPDATE dbo.Users SET PasswordHash = N'' WHERE PasswordHash IS NULL;
                    ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(500) NOT NULL;
                END

                IF COL_LENGTH('dbo.Users', 'PublicId') IS NOT NULL
                    ALTER TABLE dbo.Users ALTER COLUMN PublicId nvarchar(26) NOT NULL;

                IF COL_LENGTH('dbo.Departments', 'PublicId') IS NOT NULL
                    ALTER TABLE dbo.Departments ALTER COLUMN PublicId nvarchar(26) NOT NULL;
                """);
        }
    }
}
