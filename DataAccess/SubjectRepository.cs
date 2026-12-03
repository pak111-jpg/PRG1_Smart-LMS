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
        using var context = new AppDbContext();
        return context.Subjects
            .OrderBy(subject => subject.Name)
            .ToList();
    }

    /// <summary>
    /// All subjects alphabetically including their documents. Include() loads the
    /// documents in the same query - no reloading per subject (N+1).
    /// </summary>
    public List<Subject> GetAllWithDocuments()
    {
        using var context = new AppDbContext();
        return context.Subjects
            .Include(subject => subject.Documents)
            .OrderBy(subject => subject.Name)
            .ToList();
    }

    public bool NameExists(string name, int exceptId = 0)
    {
        name = name.Trim();

        using var context = new AppDbContext();
        return context.Subjects.Any(subject => subject.Name == name && subject.Id != exceptId);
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
