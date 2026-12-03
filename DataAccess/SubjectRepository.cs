using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Subject table. GetById and Delete come unchanged from the
/// base class Repository; this class only contains what is specific to subjects.
/// </summary>
public class SubjectRepository : Repository<Subject>, ISubjectRepository
{
    public SubjectRepository(IDbContextFactory<AppDbContext> contextFactory) : base(contextFactory)
    {
    }

    /// <summary>All subjects, alphabetically.</summary>
    public override List<Subject> GetAll()
    {
        using var context = CreateContext();
        return context.Subjects
            .AsNoTracking()
            .OrderBy(subject => subject.Name)
            .ToList();
    }

    /// <summary>
    /// All subjects alphabetically including their documents. Include() loads the
    /// documents in the same query - no reloading per subject (N+1).
    /// </summary>
    public List<Subject> GetAllWithDocuments()
    {
        using var context = CreateContext();
        return context.Subjects
            .AsNoTracking()
            .Include(subject => subject.Documents)
            .OrderBy(subject => subject.Name)
            .ToList();
    }

    /// <summary>
    /// The collation NOCASE in SQLite ignores upper and lower case only for A-Z:
    /// "FRANZÖSISCH" would not count as the same name as "Französisch". The names
    /// are therefore compared in memory - one small query over a short list.
    /// </summary>
    public bool NameExists(string name, int exceptId = 0)
    {
        name = name.Trim();

        using var context = CreateContext();
        return context.Subjects
            .Where(subject => subject.Id != exceptId)
            .Select(subject => subject.Name)
            .AsEnumerable()
            .Any(existingName => string.Equals(existingName, name, StringComparison.OrdinalIgnoreCase));
    }

    public override void Add(Subject entity)
    {
        Normalize(entity);
        if (string.IsNullOrWhiteSpace(entity.CreatedAt))
            entity.CreatedAt = DateTime.Now.ToString(Subject.CreatedAtFormat);

        base.Add(entity);
    }

    public override void Update(Subject entity)
    {
        Normalize(entity);
        base.Update(entity);
    }

    // Delete: the database deletes the documents of a subject along with it through
    // the relationship (ON DELETE CASCADE, see AppDbContext).

    /// <summary>Consistent spelling before saving: texts without leading or trailing spaces.</summary>
    private static void Normalize(Subject subject)
    {
        subject.Name = subject.Name.Trim();
        subject.Teacher = subject.Teacher?.Trim() ?? string.Empty;
    }
}
