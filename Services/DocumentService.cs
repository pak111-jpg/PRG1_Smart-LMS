using System.Globalization;
using System.IO;
using SchulApp.DataAccess;
using SchulApp.Dtos;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Business logic around documents: filing, editing, the due date overview and the
/// core process "mark as submitted". Knows only the interface IRepository
/// from the data access layer; the mapping to DTOs is done by the DocumentMapper.
/// </summary>
public class DocumentService
{
    public const int MaxTitleLength = 120;
    public const int MaxFilePathLength = 260;

    public const string MessageTitleMissing = "Gib einen Titel für das Dokument ein.";
    public const string MessageDocumentNotFound = "Dieses Dokument gibt es nicht mehr.";
    public const string MessageNoFileLinked = "Zu diesem Dokument ist keine Datei abgelegt.";

    /// <summary>Plausible range for a due date - catches typos such as the year 2206.</summary>
    public static readonly DateTime EarliestDueDate = new(2000, 1, 1);
    public static readonly DateTime LatestDueDate = new(2099, 12, 31);

    private readonly IRepository<Document> _repository;
    private readonly IRepository<Subject> _subjectRepository;

    public DocumentService(IRepository<Document> repository, IRepository<Subject> subjectRepository)
    {
        _repository = repository;
        _subjectRepository = subjectRepository;
    }

    /// <summary>The types offered when filing a document.</summary>
    public IReadOnlyList<string> GetDocumentTypes()
    {
        return DocumentTypes.All;
    }

    /// <summary>
    /// All documents of a subject: open ones first, then by due date, then by title.
    /// The database filters by subject (WHERE); the few rows are then sorted here.
    /// </summary>
    public List<DocumentDto> GetBySubject(int subjectId)
    {
        List<Document> documents = _repository.Find(document => document.SubjectId == subjectId)
            .OrderBy(document => document.IsSubmitted)
            .ThenBy(document => !document.HasDueDate)
            .ThenBy(document => document.DueDate)
            .ThenBy(document => document.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return ToDtos(documents);
    }

    /// <summary>
    /// Due date overview: open documents with a due date, ascending by due date.
    /// The database filters the open documents with a due date (WHERE). The list
    /// shows the subject name, so every document gets its subject assigned: two
    /// queries in total, no matter how many documents there are (no N+1).
    /// </summary>
    public List<DocumentDto> GetOpenDueDates()
    {
        List<Document> documents = _repository.Find(document => !document.IsSubmitted && document.DueDate != null)
            .Where(document => document.HasDueDate)
            .OrderBy(document => document.DueDate)
            .ToList();

        List<Subject> subjects = _subjectRepository.GetAll();

        foreach (Document document in documents)
        {
            document.Subject = subjects.FirstOrDefault(subject => subject.Id == document.SubjectId);
        }

        return ToDtos(documents);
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
    /// Rules: the title must not be empty or too long; without a type the default
    /// type applies, an unknown type is rejected; the due date is optional but must
    /// be plausible; the file path is optional but limited in length.
    /// </summary>
    /// <returns>The saved document.</returns>
    /// <exception cref="ValidationException">If one of the rules is violated.</exception>
    public DocumentDto Add(string title, string? type, string? filePath, DateTime? dueDate, int subjectId)
    {
        var document = new Document
        {
            Title = ValidateTitle(title),
            Type = ValidateType(type),
            FilePath = ValidateFilePath(filePath),
            DueDate = ToStorageFormat(ValidateDueDate(dueDate)),
            IsSubmitted = false,
            SubjectId = subjectId
        };

        _repository.Add(document);
        return DocumentMapper.ToDto(document, DateTime.Today);
    }

    /// <summary>The current values of a document for the edit dialog.</summary>
    /// <exception cref="ValidationException">If the document no longer exists.</exception>
    public DocumentEditDto GetForEdit(int documentId)
    {
        return DocumentMapper.ToEditDto(LoadExisting(documentId));
    }

    /// <summary>
    /// Saves the changes from the edit dialog. Same rules as for <see cref="Add"/>;
    /// status and subject stay as they are.
    /// </summary>
    /// <returns>The saved document.</returns>
    /// <exception cref="ValidationException">If a rule is violated or the document no longer exists.</exception>
    public DocumentDto Update(DocumentEditDto changes)
    {
        Document document = LoadExisting(changes.Id);

        // Check all rules first, then change the entity - so it is never half changed.
        string title = ValidateTitle(changes.Title);
        string type = ValidateType(changes.Type);
        string? filePath = ValidateFilePath(changes.FilePath);
        string? dueDate = ToStorageFormat(ValidateDueDate(changes.DueDate));

        document.Title = title;
        document.Type = type;
        document.FilePath = filePath;
        document.DueDate = dueDate;

        _repository.Update(document);
        return DocumentMapper.ToDto(document, DateTime.Today);
    }

    public void Delete(int documentId)
    {
        _repository.Delete(documentId);
    }

    /// <summary>
    /// The full path of the linked file, checked so that the UI can open it. The
    /// path is deliberately not part of the DocumentDto; the UI asks for it only
    /// when the user wants to open the file.
    /// </summary>
    /// <exception cref="ValidationException">
    /// If the document no longer exists, has no file linked or the file is not there anymore.
    /// </exception>
    public string GetFilePathToOpen(int documentId)
    {
        string? filePath = LoadExisting(documentId).FilePath;

        if (string.IsNullOrWhiteSpace(filePath))
            throw new ValidationException(MessageNoFileLinked);

        if (!File.Exists(filePath))
            throw new ValidationException($"Die Datei \"{filePath}\" wurde nicht gefunden. Wurde sie verschoben oder gelöscht?");

        return filePath;
    }

    /// <summary>Core process: toggles the submission status of a document.</summary>
    /// <returns>The new status: true = submitted.</returns>
    /// <exception cref="ValidationException">If the document no longer exists.</exception>
    public bool ToggleSubmission(DocumentDto document)
    {
        bool isNowSubmitted = !document.IsSubmitted;
        SetSubmitted(document.Id, isNowSubmitted);
        return isNowSubmitted;
    }

    /// <summary>Marks a document as submitted - it thereby drops out of the due date overview.</summary>
    /// <exception cref="ValidationException">If the document no longer exists.</exception>
    public void MarkAsSubmitted(int documentId)
    {
        SetSubmitted(documentId, true);
    }

    private void SetSubmitted(int documentId, bool isSubmitted)
    {
        Document document = LoadExisting(documentId);
        document.IsSubmitted = isSubmitted;
        _repository.Update(document);
    }

    private Document LoadExisting(int documentId)
    {
        return _repository.GetById(documentId)
               ?? throw new ValidationException(MessageDocumentNotFound);
    }

    /// <returns>The trimmed title.</returns>
    private static string ValidateTitle(string? title)
    {
        string trimmed = title?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
            throw new ValidationException(MessageTitleMissing);

        if (trimmed.Length > MaxTitleLength)
            throw new ValidationException($"Der Titel darf höchstens {MaxTitleLength} Zeichen lang sein.");

        return trimmed;
    }

    /// <returns>The type, or the default type if none was given.</returns>
    private static string ValidateType(string? type)
    {
        if (string.IsNullOrWhiteSpace(type)) return DocumentTypes.Default;

        string trimmed = type.Trim();
        if (!DocumentTypes.All.Contains(trimmed))
            throw new ValidationException($"Den Typ \"{trimmed}\" gibt es nicht. Wähle einen Typ aus der Liste.");

        return trimmed;
    }

    /// <returns>The trimmed path, or null if no file is linked.</returns>
    private static string? ValidateFilePath(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return null;

        string trimmed = filePath.Trim();
        if (trimmed.Length > MaxFilePathLength)
            throw new ValidationException($"Der Dateipfad darf höchstens {MaxFilePathLength} Zeichen lang sein.");

        return trimmed;
    }

    private static DateTime? ValidateDueDate(DateTime? dueDate)
    {
        if (!dueDate.HasValue) return null;

        DateTime date = dueDate.Value.Date;
        if (date < EarliestDueDate || date > LatestDueDate)
            throw new ValidationException(
                $"Die Frist muss zwischen {EarliestDueDate.Year} und {LatestDueDate.Year} liegen.");

        return date;
    }

    private static string? ToStorageFormat(DateTime? dueDate)
    {
        return dueDate?.ToString(Document.DueDateFormat, CultureInfo.InvariantCulture);
    }

    private static List<DocumentDto> ToDtos(List<Document> documents)
    {
        DateTime today = DateTime.Today;

        return documents
            .Select(document => DocumentMapper.ToDto(document, today))
            .ToList();
    }
}
