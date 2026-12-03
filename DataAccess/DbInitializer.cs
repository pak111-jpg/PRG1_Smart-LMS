using Microsoft.EntityFrameworkCore;

namespace SchulApp.DataAccess;

/// <summary>
/// Brings the SQLite database up to date at startup. The schema comes from the
/// EF Core migrations in the Migrations folder.
/// </summary>
public static class DbInitializer
{
    /// <summary>Creates the database or applies all migrations that are still missing.</summary>
    public static void Initialize()
    {
        using var context = new AppDbContext();
        context.Database.Migrate();
    }
}
