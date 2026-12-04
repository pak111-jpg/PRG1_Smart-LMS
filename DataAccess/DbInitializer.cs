using Microsoft.EntityFrameworkCore;

namespace SchulApp.DataAccess;

/// <summary>
/// Brings the SQLite database up to date at startup. The schema comes from the
/// EF Core migrations in the Migrations folder.
/// </summary>
public class DbInitializer : IDbInitializer
{
    public void Initialize()
    {
        using var context = new AppDbContext();
        context.Database.Migrate();
    }
}
