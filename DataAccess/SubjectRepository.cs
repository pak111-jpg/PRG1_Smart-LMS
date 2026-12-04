using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Subject table. Everything except the sort order and the
/// consistent spelling comes from the generic base class Repository.
/// Deleting a subject also deletes its documents in the database
/// (ON DELETE CASCADE, see AppDbContext).
/// </summary>
public class SubjectRepository : Repository<Subject>
{
    /// <summary>All subjects, alphabetically.</summary>
    public override List<Subject> GetAll()
    {
        using var context = new AppDbContext();
        return context.Subjects
            .AsNoTracking()
            .OrderBy(subject => subject.Name)
            .ToList();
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

    /// <summary>Consistent spelling before saving: name in upper case, texts without leading or trailing spaces.</summary>
    private static void Normalize(Subject subject)
    {
        subject.Name = Subject.NormalizeName(subject.Name);
        subject.Teacher = subject.Teacher?.Trim() ?? string.Empty;
    }
}
