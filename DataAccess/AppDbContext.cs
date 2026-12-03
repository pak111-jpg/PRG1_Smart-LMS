using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Access to the database through Entity Framework Core. A context is meant for
/// short, self-contained operations: the repositories get one from the
/// <see cref="AppDbContextFactory"/> per method and dispose it with using - never
/// keep it as a long-lived field.
/// </summary>
public class AppDbContext : DbContext
{
    public DbSet<Subject> Subjects { get; set; } = null!;
    public DbSet<Document> Documents { get; set; } = null!;

    /// <summary>Uses the connection string from <see cref="DatabaseSettings"/> (also used by the EF Core tools).</summary>
    public AppDbContext()
    {
    }

    /// <summary>Uses ready-made options, e.g. an in-memory SQLite database in the tests.</summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Only if no options were passed in through the constructor.
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlite(DatabaseSettings.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Subject>(subject =>
        {
            // Singular table name, not the name of the DbSet.
            subject.ToTable("Subject");

            // NOCASE: sorting and name comparison ignore upper and lower case.
            subject.Property(s => s.Name).UseCollation("NOCASE");
        });

        modelBuilder.Entity<Document>(document =>
        {
            document.ToTable("Document");
            document.Property(d => d.Title).UseCollation("NOCASE");

            // 1:N relationship: one subject has many documents. If the subject is
            // deleted, the database deletes its documents too (ON DELETE CASCADE).
            document.HasOne(d => d.Subject)
                .WithMany(s => s.Documents)
                .HasForeignKey(d => d.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // The due date overview sorts and filters by due date.
            document.HasIndex(d => d.DueDate);
        });
    }
}
