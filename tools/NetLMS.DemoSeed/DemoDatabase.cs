using Microsoft.EntityFrameworkCore;
using NetLMS.Infrastructure.Persistence;

namespace NetLMS.DemoSeed;

internal static class DemoDatabase
{
    // Back to a freshly migrated database: only the reference data the migrations load stays, and
    // the label scheme templates. Constraints are off meanwhile, so no delete order is needed.
    public static Task WipeAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        return db.Database.ExecuteSqlRawAsync("""
            DECLARE @off nvarchar(max) = N'', @delete nvarchar(max) = N'', @on nvarchar(max) = N'';
            SELECT
                @off += N'ALTER TABLE ' + QUOTENAME(name) + N' NOCHECK CONSTRAINT ALL;',
                @delete += N'DELETE FROM ' + QUOTENAME(name) + IIF(name = N'LabelSchemes', N' WHERE OrganizationId IS NOT NULL', N'') + N';',
                @on += N'ALTER TABLE ' + QUOTENAME(name) + N' WITH CHECK CHECK CONSTRAINT ALL;'
            FROM sys.tables
            WHERE name NOT IN (N'__EFMigrationsHistory', N'DataProtectionKeys', N'DeweyTags', N'MalagaEntries');
            BEGIN TRANSACTION;
            EXEC (@off);
            EXEC (@delete);
            EXEC (@on);
            COMMIT;
            """, cancellationToken);
    }
}
