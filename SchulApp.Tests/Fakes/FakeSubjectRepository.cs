using SchulApp.DataAccess;
using SchulApp.Models;

namespace SchulApp.Tests.Fakes;

/// <summary>
/// In-memory variant of ISubjectRepository for unit tests: a list instead of a
/// database. This is only possible because the services work against the
/// interface and not against the concrete SubjectRepository class.
/// </summary>
public class FakeSubjectRepository : ISubjectRepository
{
    private readonly List<Subject> _subjects = new();
    private int _nextId = 1;

    public List<Subject> GetAll()
    {
        return _subjects.OrderBy(subject => subject.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>In the fake the documents hang directly on the Subject object - no reloading needed.</summary>
    public List<Subject> GetAllWithDocuments()
    {
        return GetAll();
    }

    public Subject? GetById(int id)
    {
        return _subjects.FirstOrDefault(subject => subject.Id == id);
    }

    /// <summary>Like the database (collation NOCASE): upper and lower case are ignored.</summary>
    public bool NameExists(string name, int exceptId = 0)
    {
        return _subjects.Any(subject => subject.Id != exceptId
                                        && string.Equals(subject.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public void Add(Subject entity)
    {
        entity.Id = _nextId++;
        _subjects.Add(entity);
    }

    public void Update(Subject entity)
    {
        int position = _subjects.FindIndex(subject => subject.Id == entity.Id);
        if (position >= 0) _subjects[position] = entity;
    }

    public void Delete(int id)
    {
        _subjects.RemoveAll(subject => subject.Id == id);
    }
}
