using SchulApp.Models;

namespace SchulApp.DataAccess;

/// <summary>
/// Contract for data access to subjects: the five standard methods from
/// IRepository plus what only subjects need.
/// </summary>
public interface ISubjectRepository : IRepository<Subject>
{
    /// <summary>All subjects alphabetically, each with its documents (navigation property filled).</summary>
    List<Subject> GetAllWithDocuments();

    /// <summary>Checks whether a subject name is already taken (optionally excluding one id).</summary>
    bool NameExists(string name, int exceptId = 0);
}
