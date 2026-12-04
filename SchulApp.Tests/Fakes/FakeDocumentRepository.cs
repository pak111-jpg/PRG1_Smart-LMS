using SchulApp.DataAccess;
using SchulApp.Models;

namespace SchulApp.Tests.Fakes;

/// <summary>
/// In-memory variant of IDocumentRepository for unit tests: a list instead of a
/// database. Filter and sorting are rebuilt as simply as possible - the services
/// are under test, not this fake.
/// </summary>
public class FakeDocumentRepository : IDocumentRepository
{
    private readonly List<Document> _documents = new();
    private int _nextId = 1;

    public List<Document> GetAll()
    {
        return _documents.ToList();
    }

    public Document? GetById(int id)
    {
        return _documents.FirstOrDefault(document => document.Id == id);
    }

    public List<Document> GetBySubject(int subjectId)
    {
        return _documents
            .Where(document => document.SubjectId == subjectId)
            .OrderBy(document => document.IsSubmitted)
            .ThenBy(document => document.DueDate == null)
            .ThenBy(document => document.DueDate)
            .ThenBy(document => document.Title)
            .ToList();
    }

    public List<Document> GetOpenDueDates()
    {
        return _documents
            .Where(document => !document.IsSubmitted && document.HasDueDate)
            .OrderBy(document => document.DueDate)
            .ToList();
    }

    public List<Document> Search(string searchText, DocumentFilter filter, DocumentSortOrder sortOrder)
    {
        IEnumerable<Document> matches = _documents
            .Where(document => document.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase));

        matches = filter switch
        {
            DocumentFilter.Open => matches.Where(document => !document.IsSubmitted),
            DocumentFilter.Submitted => matches.Where(document => document.IsSubmitted),
            DocumentFilter.Overdue => matches.Where(document => document.IsOverdueOn(DateTime.Today)),
            _ => matches
        };

        return matches.OrderBy(document => document.Title).ToList();
    }

    public void Add(Document entity)
    {
        entity.Id = _nextId++;
        _documents.Add(entity);
    }

    public void Update(Document entity)
    {
        int position = _documents.FindIndex(document => document.Id == entity.Id);
        if (position >= 0) _documents[position] = entity;
    }

    public void Delete(int id)
    {
        _documents.RemoveAll(document => document.Id == id);
    }

    public bool SetSubmitted(int id, bool isSubmitted)
    {
        var document = GetById(id);
        if (document == null) return false;

        document.IsSubmitted = isSubmitted;
        return true;
    }
}
