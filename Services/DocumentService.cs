using SchulApp.DataAccess;
using SchulApp.Dtos;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Business logic around documents: filing, the due date overview and the core
/// process "mark as submitted". Knows only the interface IDocumentRepository from
/// the data access layer; the mapping to DTOs is done by the DocumentMapper.
/// </summary>
public class DocumentService
{
    private readonly IDocumentRepository _repository;

    public DocumentService(IDocumentRepository repository)
    {
        _repository = repository;
    }

    /// <summary>The types offered when filing a document.</summary>
    public IReadOnlyList<string> GetDocumentTypes()
    {
        return DocumentTypes.All;
    }

    /// <summary>All documents of a subject: open ones first, then by due date, then by title.</summary>
    public List<DocumentDto> GetBySubject(int subjectId)
    {
        return ToDtos(_repository.GetBySubject(subjectId));
    }

    /// <summary>Due date overview: open documents with a due date, ascending by due date.</summary>
    public List<DocumentDto> GetOpenDueDates()
    {
        return ToDtos(_repository.GetOpenDueDates());
    }

    /// <summary>
    /// Overview of all documents across all subjects - searched, filtered and
    /// sorted. An empty search text means "do not restrict by title".
    /// </summary>
    public List<DocumentDto> Search(string? searchText, DocumentFilter filter, DocumentSortOrder sortOrder)
    {
        return ToDtos(_repository.Search(searchText?.Trim() ?? string.Empty, filter, sortOrder));
    }

    public int CountOpen(List<DocumentDto> documents)
    {
        return documents.Count(document => !document.IsSubmitted);
    }

    public int CountOverdue(List<DocumentDto> documents)
    {
        return documents.Count(document => document.IsOverdue);
    }

    /// <summary>
    /// Files a new, open document in a subject.
    /// Rules: the title must not be empty; without a type the default type applies.
    /// </summary>
    /// <returns>The saved document.</returns>
    /// <exception cref="ValidationException">If the title is empty.</exception>
    public DocumentDto Add(string title, string? type, string? filePath, DateTime? dueDate, int subjectId)
    {
        title = title.Trim();

        if (title.Length == 0)
            throw new ValidationException("Gib einen Titel für das Dokument ein.");

        var document = new Document
        {
            Title = title,
            Type = string.IsNullOrWhiteSpace(type) ? DocumentTypes.Default : type.Trim(),
            FilePath = filePath?.Trim(),
            DueDate = dueDate?.ToString(Document.DueDateFormat),
            IsSubmitted = false,
            SubjectId = subjectId
        };

        _repository.Add(document);
        return DocumentMapper.ToDto(document, DateTime.Today);
    }

    public void Delete(int documentId)
    {
        _repository.Delete(documentId);
    }

    /// <summary>Core process: toggles the submission status of a document.</summary>
    /// <returns>The new status: true = submitted.</returns>
    public bool ToggleSubmission(DocumentDto document)
    {
        bool isNowSubmitted = !document.IsSubmitted;
        _repository.SetSubmitted(document.Id, isNowSubmitted);
        return isNowSubmitted;
    }

    /// <summary>Marks a document as submitted - it thereby drops out of the due date overview.</summary>
    public void MarkAsSubmitted(int documentId)
    {
        _repository.SetSubmitted(documentId, true);
    }

    private static List<DocumentDto> ToDtos(List<Document> documents)
    {
        DateTime today = DateTime.Today;

        return documents
            .Select(document => DocumentMapper.ToDto(document, today))
            .ToList();
    }
}
