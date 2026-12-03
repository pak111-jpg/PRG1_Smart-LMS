using Microsoft.EntityFrameworkCore;
using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Repository for the Document table including the due date overview, the search
/// and the workflow "mark as submitted". GetAll, GetById and Delete come unchanged
/// from the base class Repository.
/// </summary>
public class DocumentRepository : Repository<Document>, IDocumentRepository
{
    /// <summary>Escape character for LIKE, so % and _ in the search text count as normal characters.</summary>
    public const string LikeEscapeCharacter = "\\";

    public DocumentRepository(IDbContextFactory<AppDbContext> contextFactory) : base(contextFactory)
    {
    }

    /// <summary>
    /// The documents of one subject, without Include(): the subject is already known
    /// to the caller, a JOIN would only make the query bigger. Lazy loading is not
    /// enabled, so Document.Subject simply stays empty - no hidden extra queries.
    /// </summary>
    public List<Document> GetBySubject(int subjectId)
    {
        using var context = CreateContext();

        var openFirst = context.Documents
            .AsNoTracking()
            .Where(document => document.SubjectId == subjectId)
            .OrderBy(document => document.IsSubmitted);

        return SortByDueDate(openFirst).ToList();
    }

    /// <summary>
    /// Due date overview. Include() loads the related subject in the same query
    /// (JOIN across the 1:N relationship) - this fills Document.Subject.
    /// </summary>
    public List<Document> GetOpenDueDates()
    {
        using var context = CreateContext();
        return context.Documents
            .AsNoTracking()
            .Include(document => document.Subject)
            .Where(document => !document.IsSubmitted && document.DueDate != null && document.DueDate != "")
            .OrderBy(document => document.DueDate)
            .ToList();
    }

    /// <summary>
    /// Overview across all subjects. The query is composed step by step and only
    /// executed as one single SQL statement by ToList().
    /// </summary>
    public List<Document> Search(string searchText, DocumentFilter filter, DocumentSortOrder sortOrder)
    {
        using var context = CreateContext();

        IQueryable<Document> query = context.Documents
            .AsNoTracking()
            .Include(document => document.Subject);
        query = FilterByTitle(query, searchText);
        query = FilterByStatus(query, filter);
        query = Sort(query, sortOrder);

        return query.ToList();
    }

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
    /// Core of the workflow: sets IsSubmitted in the database.
    /// Once IsSubmitted is true, the document automatically drops out of the due date query.
    /// </summary>
    /// <returns>false if there is no document with this id (e.g. deleted in the meantime).</returns>
    public bool SetSubmitted(int id, bool isSubmitted)
    {
        using var context = CreateContext();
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
