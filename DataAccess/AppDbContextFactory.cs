using Microsoft.EntityFrameworkCore;

namespace SchulApp.DataAccess;

/// <summary>
/// Creates a new, short-lived <see cref="AppDbContext"/> for every repository method.
/// The repositories only know the interface IDbContextFactory from EF Core; which
/// database is behind it is decided at one place: in the app the SQLite file, in the
/// integration tests an in-memory SQLite database.
/// </summary>
public class AppDbContextFactory : IDbContextFactory<AppDbContext>
{
    private readonly DbContextOptions<AppDbContext>? _options;

    /// <summary>The database from <see cref="DatabaseSettings"/> - the normal case in the app.</summary>
    public AppDbContextFactory()
    {
    }

    /// <summary>A database configured from outside, e.g. in-memory SQLite in the tests.</summary>
    public AppDbContextFactory(DbContextOptions<AppDbContext> options)
    {
        _options = options;
    }

    public AppDbContext CreateDbContext()
    {
        return _options == null ? new AppDbContext() : new AppDbContext(_options);
    }
}
