using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Contract for data access to documents: the five standard methods from
/// IRepository plus the queries and the workflow that only documents need.
/// </summary>
public interface IDocumentRepository : IRepository<Document>
{
    /// <summary>All documents of a subject: open ones first, then by due date, then by title.</summary>
    List<Document> GetBySubject(int subjectId);

    /// <summary>All open documents with a due date, ascending by due date, including the subject.</summary>
    List<Document> GetOpenDueDates();

    /// <summary>All documents across all subjects including the subject - searched, filtered and sorted.</summary>
    List<Document> Search(string searchText, DocumentFilter filter, DocumentSortOrder sortOrder);

    /// <summary>Core of the workflow: sets the submission status of a document.</summary>
    /// <returns>false if there is no document with this id.</returns>
    bool SetSubmitted(int id, bool isSubmitted);
}
