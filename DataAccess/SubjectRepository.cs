using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Subject table. GetById and Delete come unchanged from the
/// base class Repository; this class only contains what is specific to subjects.
/// </summary>
public class SubjectRepository : Repository<Subject>, ISubjectRepository
{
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
    /// Names are stored in upper case (see <see cref="Subject.NormalizeName"/>), so
    /// the check is a plain equality comparison that the database answers itself.
    /// </summary>
    public bool NameExists(string name, int exceptId = 0)
    {
        string normalizedName = Subject.NormalizeName(name);

        using var context = CreateContext();
        return context.Subjects
            .Any(subject => subject.Id != exceptId && subject.Name == normalizedName);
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

    /// <summary>Consistent spelling before saving: name in upper case, texts without leading or trailing spaces.</summary>
    private static void Normalize(Subject subject)
    {
        subject.Name = Subject.NormalizeName(subject.Name);
        subject.Teacher = subject.Teacher?.Trim() ?? string.Empty;
    }
}
