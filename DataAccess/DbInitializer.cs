using Microsoft.EntityFrameworkCore;

namespace SchulApp.DataAccess;

/// <summary>
/// Brings the SQLite database up to date at startup. The schema comes from the
/// EF Core migrations in the Migrations folder.
/// </summary>
public class DbInitializer : IDbInitializer
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public DbInitializer(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public void Initialize()
    {
        using var context = _contextFactory.CreateDbContext();
        context.Database.Migrate();
    }
}
