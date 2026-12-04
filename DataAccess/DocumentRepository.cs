using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Document table. Every method creates its own short-lived
/// context and disposes it with using.
/// </summary>
public class DocumentRepository : IRepository<Document>
{
    public List<Document> GetAll()
    {
        using var context = new AppDbContext();
        return context.Documents.AsNoTracking().ToList();
    }

    public Document? GetById(int id)
    {
        using var context = new AppDbContext();
        return context.Documents.Find(id);
    }

    public void Add(Document entity)
    {
        Normalize(entity);

        using var context = new AppDbContext();
        context.Documents.Add(entity);

        // On save, EF Core writes the new id directly into the entity.
        context.SaveChanges();
    }

    public void Update(Document entity)
    {
        Normalize(entity);

        using var context = new AppDbContext();

        // Mark only this one entity as modified - a subject that was loaded along
        // with it (Document.Subject) is not saved.
        context.Entry(entity).State = EntityState.Modified;
        context.SaveChanges();
    }

    public void Delete(int id)
    {
        using var context = new AppDbContext();
        var document = context.Documents.Find(id);
        if (document == null) return;

        context.Documents.Remove(document);
        context.SaveChanges();
    }

    /// <summary>
    /// Consistent spelling before saving: texts without leading or trailing spaces;
    /// an empty file path and an empty due date are stored as NULL.
    /// </summary>
    private static void Normalize(Document document)
    {
        document.Title = document.Title.Trim();
        document.Type = document.Type?.Trim() ?? string.Empty;
        document.FilePath = string.IsNullOrWhiteSpace(document.FilePath) ? null : document.FilePath;
        document.DueDate = string.IsNullOrWhiteSpace(document.DueDate) ? null : document.DueDate;
    }
}
