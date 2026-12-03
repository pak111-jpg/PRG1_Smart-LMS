using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SchulApp.DataAccess;

namespace SchulApp.Tests.Integration;

/// <summary>
/// A real SQLite database that only lives in memory - a new, empty one per test.
/// Unlike the fakes, the real repository classes, the real LINQ queries and the
/// real migrations run against it. The connection stays open for the whole test;
/// once it is closed, the in-memory database is gone.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    /// <param name="applyMigrations">false = empty database without tables, e.g. to test the migrations themselves.</param>
    public SqliteTestDatabase(bool applyMigrations = true)
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        EnableForeignKeys();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(Queries)
            // Every test builds its own options; EF Core would otherwise stop after 20 of them.
            .ConfigureWarnings(warnings => warnings.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning))
            .Options;

        ContextFactory = new AppDbContextFactory(options);

        if (applyMigrations)
            new DbInitializer(ContextFactory).Initialize();

        Queries.Reset();
    }

    /// <summary>The factory to pass to the real repositories.</summary>
    public AppDbContextFactory ContextFactory { get; }

    /// <summary>Number of SQL queries since the last <see cref="QueryCounter.Reset"/>.</summary>
    public QueryCounter Queries { get; } = new();

    public void Dispose()
    {
        _connection.Dispose();
    }

    /// <summary>Like in the app: deleting a subject also deletes its documents (ON DELETE CASCADE).</summary>
    private void EnableForeignKeys()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
    }
}
