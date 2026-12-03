using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Document table including the due date overview, the search
/// and the workflow "mark as submitted". Every method creates its own short-lived
/// context and disposes it with using.
/// </summary>
public class DocumentRepository : IDocumentRepository
{
    /// <summary>Escape character for LIKE, so % and _ in the search text count as normal characters.</summary>
    public const string LikeEscapeCharacter = "\\";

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

    /// <summary>
    /// The documents of one subject. The subject is already known to the caller, so
    /// Document.Subject stays empty here.
    /// </summary>
    public List<Document> GetBySubject(int subjectId)
    {
        using var context = new AppDbContext();

        var openFirst = context.Documents
            .AsNoTracking()
            .Where(document => document.SubjectId == subjectId)
            .OrderBy(document => document.IsSubmitted);

        return SortByDueDate(openFirst).ToList();
    }

    /// <summary>
    /// Due date overview. The list shows the subject name, so the subjects are
    /// assigned to the documents afterwards (see <see cref="AssignSubjects"/>).
    /// </summary>
    public List<Document> GetOpenDueDates()
    {
        using var context = new AppDbContext();

        List<Document> documents = context.Documents
            .AsNoTracking()
            .Where(document => !document.IsSubmitted && document.DueDate != null && document.DueDate != "")
            .OrderBy(document => document.DueDate)
            .ToList();

        AssignSubjects(context, documents);
        return documents;
    }

    /// <summary>
    /// Overview across all subjects. The query is composed step by step and only
    /// executed as one single SQL statement by ToList().
    /// </summary>
    public List<Document> Search(string searchText, DocumentFilter filter, DocumentSortOrder sortOrder)
    {
        using var context = new AppDbContext();

        IQueryable<Document> query = context.Documents.AsNoTracking();
        query = FilterByTitle(query, searchText);
        query = FilterByStatus(query, filter);
        query = Sort(query, sortOrder);

        List<Document> documents = query.ToList();
        AssignSubjects(context, documents);
        return documents;
    }

    /// <summary>
    /// Fills Document.Subject for the given documents: loads all subjects with one
    /// more query and assigns them through SubjectId. Lazy loading is not enabled,
    /// so without this step Document.Subject would stay empty.
    /// </summary>
    private static void AssignSubjects(AppDbContext context, List<Document> documents)
    {
        Dictionary<int, Subject> subjects = context.Subjects
            .AsNoTracking()
            .ToDictionary(subject => subject.Id);

        foreach (Document document in documents)
        {
            if (subjects.TryGetValue(document.SubjectId, out Subject? subject))
                document.Subject = subject;
        }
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
    /// Core of the workflow: sets IsSubmitted in the database.
    /// Once IsSubmitted is true, the document automatically drops out of the due date query.
    /// </summary>
    /// <returns>false if there is no document with this id (e.g. deleted in the meantime).</returns>
    public bool SetSubmitted(int id, bool isSubmitted)
    {
        using var context = new AppDbContext();
        var document = context.Documents.Find(id);
        if (document == null) return false;

        document.IsSubmitted = isSubmitted;
        context.SaveChanges();
        return true;
    }

    private static IQueryable<Document> FilterByTitle(IQueryable<Document> query, string searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText)) return query;

        // In SQLite, LIKE ignores case only for A-Z. To also find umlauts
        // ("PRÜF" finds "Prüfung"), the title is additionally compared with the
        // lower-case and the upper-case variant of the search text.
        var pattern = $"%{EscapeLikePattern(searchText.Trim())}%";
        var patternLower = pattern.ToLowerInvariant();
        var patternUpper = pattern.ToUpperInvariant();

        return query.Where(document => EF.Functions.Like(document.Title, pattern, LikeEscapeCharacter)
                                       || EF.Functions.Like(document.Title, patternLower, LikeEscapeCharacter)
                                       || EF.Functions.Like(document.Title, patternUpper, LikeEscapeCharacter));
    }

    /// <summary>
    /// % and _ are wildcards in LIKE. The user means them literally ("50%" should not
    /// also find "500"), so they are prefixed with the escape character.
    /// </summary>
    public static string EscapeLikePattern(string text)
    {
        return text
            .Replace(LikeEscapeCharacter, LikeEscapeCharacter + LikeEscapeCharacter)
            .Replace("%", LikeEscapeCharacter + "%")
            .Replace("_", LikeEscapeCharacter + "_");
    }

    private static IQueryable<Document> FilterByStatus(IQueryable<Document> query, DocumentFilter filter)
    {
        return filter switch
        {
            DocumentFilter.Open => query.Where(document => !document.IsSubmitted),
            DocumentFilter.Submitted => query.Where(document => document.IsSubmitted),
            DocumentFilter.Overdue => FilterOverdue(query),
            _ => query
        };
    }

    private static IQueryable<Document> FilterOverdue(IQueryable<Document> query)
    {
        // The storage format of the due date sorts as text the same way as a date,
        // so a text comparison is enough in the database.
        var today = DateTime.Today.ToString(Document.DueDateFormat);

        return query.Where(document => !document.IsSubmitted
                                       && document.DueDate != null && document.DueDate != ""
                                       && string.Compare(document.DueDate, today) < 0);
    }

    private static IQueryable<Document> Sort(IQueryable<Document> query, DocumentSortOrder sortOrder)
    {
        return sortOrder switch
        {
            DocumentSortOrder.Title => query.OrderBy(document => document.Title),
            DocumentSortOrder.Subject => query
                .OrderBy(document => document.Subject!.Name)
                .ThenBy(document => document.Title),
            _ => query
                .OrderBy(document => document.DueDate == null || document.DueDate == "")
                .ThenBy(document => document.DueDate)
                .ThenBy(document => document.Title)
        };
    }

    /// <summary>
    /// Appends to an existing sort order: documents without a due date last,
    /// otherwise earliest due date first, then by title.
    /// </summary>
    private static IOrderedQueryable<Document> SortByDueDate(IOrderedQueryable<Document> presorted)
    {
        return presorted
            .ThenBy(document => document.DueDate == null || document.DueDate == "")
            .ThenBy(document => document.DueDate)
            .ThenBy(document => document.Title);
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
