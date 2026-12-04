using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Subject table. Every method creates its own short-lived
/// context and disposes it with using.
/// </summary>
public class SubjectRepository : IRepository<Subject>
{
    /// <summary>
    /// All subjects, alphabetically. AsNoTracking: the context is disposed right
    /// after the query, so EF Core does not need to track the loaded objects.
    /// </summary>
    public List<Subject> GetAll()
    {
        using var context = new AppDbContext();
        return context.Subjects
            .AsNoTracking()
            .OrderBy(subject => subject.Name)
            .ToList();
    }

    public Subject? GetById(int id)
    {
        using var context = new AppDbContext();
        return context.Subjects.Find(id);
    }

    public void Add(Subject entity)
    {
        Normalize(entity);
        if (string.IsNullOrWhiteSpace(entity.CreatedAt))
            entity.CreatedAt = DateTime.Now.ToString(Subject.CreatedAtFormat);

        using var context = new AppDbContext();
        context.Subjects.Add(entity);

        // On save, EF Core writes the new id directly into the entity.
        context.SaveChanges();
    }

    public void Update(Subject entity)
    {
        Normalize(entity);

        using var context = new AppDbContext();

        // Mark only this one entity as modified - the documents that may have been
        // loaded along with it are not saved.
        context.Entry(entity).State = EntityState.Modified;
        context.SaveChanges();
    }

    /// <summary>
    /// The database deletes the documents of a subject along with it through the
    /// relationship (ON DELETE CASCADE, see AppDbContext).
    /// </summary>
    public void Delete(int id)
    {
        using var context = new AppDbContext();
        var subject = context.Subjects.Find(id);
        if (subject == null) return;

        context.Subjects.Remove(subject);
        context.SaveChanges();
    }

    /// <summary>Consistent spelling before saving: name in upper case, texts without leading or trailing spaces.</summary>
    private static void Normalize(Subject subject)
    {
        subject.Name = Subject.NormalizeName(subject.Name);
        subject.Teacher = subject.Teacher?.Trim() ?? string.Empty;
    }
}
