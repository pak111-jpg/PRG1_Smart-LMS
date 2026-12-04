using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Document table. Everything except the consistent spelling
/// before saving comes from the generic base class Repository.
/// </summary>
public class DocumentRepository : Repository<Document>
{
    public override void Add(Document entity)
    {
        Normalize(entity);
        base.Add(entity);
    }

    public override void Update(Document entity)
    {
        Normalize(entity);
        base.Update(entity);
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
