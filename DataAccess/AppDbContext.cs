using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Access to the database through Entity Framework Core. A context is meant for
/// short, self-contained operations: the repositories create one per method and
/// dispose it with using - never keep it as a long-lived field.
/// </summary>
public class AppDbContext : DbContext
{
    public DbSet<Subject> Subjects { get; set; } = null!;
    public DbSet<Document> Documents { get; set; } = null!;

    /// <summary>The connection string comes from <see cref="DatabaseSettings"/> (also used by the EF Core tools).</summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite(DatabaseSettings.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Subject>(subject =>
        {
            // Singular table name, not the name of the DbSet.
            subject.ToTable("Subject");

            // The collation stays from earlier versions. Names are stored in upper
            // case today (Subject.NormalizeName), so it no longer matters.
            subject.Property(s => s.Name).UseCollation("NOCASE");

            // Every subject exists only once - the database guarantees it too.
            subject.HasIndex(s => s.Name).IsUnique();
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
