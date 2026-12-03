using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SchulApp.DataAccess;
using SchulApp.Models;

namespace SchulApp.Tests.Integration;

/// <summary>
/// The EF Core migrations against a real (in-memory) SQLite database: they must run
/// on an empty database, a second start must not destroy anything, and the
/// hand-written migration to English names must keep existing data.
/// </summary>
public class DbInitializerTests
{
    private const string FirstMigration = "20260918062224_InitialDbCreation";

    [Fact]
    public void Initialize_EmptyDatabase_AppliesAllMigrations()
    {
        // Arrange
        using var database = new SqliteTestDatabase(applyMigrations: false);
        var initializer = new DbInitializer(database.ContextFactory);

        // Act
        initializer.Initialize();

        // Assert
        using var context = database.ContextFactory.CreateDbContext();
        Assert.Empty(context.Database.GetPendingMigrations());
        Assert.Equal(context.Database.GetMigrations().Count(), context.Database.GetAppliedMigrations().Count());
    }

    [Fact]
    public void Initialize_CalledAgainOnExistingDatabase_KeepsData()
    {
        // Arrange
        using var database = new SqliteTestDatabase();
        var subjects = new SubjectRepository(database.ContextFactory);
        subjects.Add(new Subject { Name = "Mathematik" });

        // Act
        new DbInitializer(database.ContextFactory).Initialize();

        // Assert
        Assert.Single(subjects.GetAll());
    }

    [Fact]
    public void Initialize_DatabaseWithGermanSchema_CopiesDataIntoEnglishTables()
    {
        // Arrange: a database at the state of the first migration (German names) with data.
        using var database = new SqliteTestDatabase(applyMigrations: false);
        using (var context = database.ContextFactory.CreateDbContext())
        {
            context.GetService<IMigrator>().Migrate(FirstMigration);
            context.Database.ExecuteSqlRaw(
                "INSERT INTO Fach (Id, Name, Lehrperson, Erstellt) " +
                "VALUES (1, 'Mathematik', 'T. Muster', '2026-09-01 08:00:00');");
            context.Database.ExecuteSqlRaw(
                "INSERT INTO Dokument (Id, Titel, Typ, Dateipfad, Frist, Abgegeben, FachId) " +
                "VALUES (1, 'Serie 1', 'Auftrag', NULL, '2026-09-20', 1, 1);");
        }

        // Act: the remaining migration, as on the first start of the new version.
        new DbInitializer(database.ContextFactory).Initialize();

        // Assert
        var subject = Assert.Single(new SubjectRepository(database.ContextFactory).GetAllWithDocuments());
        Assert.Equal("Mathematik", subject.Name);
        Assert.Equal("T. Muster", subject.Teacher);
        Assert.Equal("2026-09-01 08:00:00", subject.CreatedAt);

        var document = Assert.Single(subject.Documents);
        Assert.Equal("Serie 1", document.Title);
        Assert.Equal("2026-09-20", document.DueDate);
        Assert.True(document.IsSubmitted, "The submission status was lost during the migration");
    }
}
