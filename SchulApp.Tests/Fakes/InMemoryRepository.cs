using System.Linq.Expressions;
using SchulApp.DataAccess;
using SchulApp.Models;

namespace SchulApp.Tests.Fakes;

/// <summary>
/// Stand-in for a repository: keeps the entities in a list instead of a database.
/// The services get it through the interface IRepository&lt;T&gt; - they cannot tell
/// the difference. That is what makes the service logic testable without SQLite.
/// </summary>
public class InMemoryRepository<T> : IRepository<T> where T : class
{
    private readonly List<T> _items = new();
    private readonly Func<T, int> _getId;
    private readonly Action<T, int> _setId;
    private int _nextId = 1;

    /// <summary>
    /// How often data was read (GetAll, GetById, Find) - one call stands for one
    /// query in the real repository. This makes the N+1 problem visible in tests.
    /// </summary>
    public int QueryCount { get; private set; }

    /// <param name="getId">Reads the id of an entity.</param>
    /// <param name="setId">Sets the id of a new entity - like the database does on saving.</param>
    public InMemoryRepository(Func<T, int> getId, Action<T, int> setId)
    {
        _getId = getId;
        _setId = setId;
    }

    public List<T> GetAll()
    {
        QueryCount++;
        return _items.ToList();
    }

    public T? GetById(int id)
    {
        QueryCount++;
        return _items.FirstOrDefault(item => _getId(item) == id);
    }

    public List<T> Find(Expression<Func<T, bool>> filter)
    {
        QueryCount++;
        return _items.Where(filter.Compile()).ToList();
    }

    /// <summary>Sets the query counter back to zero, e.g. after the arrange part of a test.</summary>
    public void ResetQueryCount()
    {
        QueryCount = 0;
    }

    public void Add(T entity)
    {
        _setId(entity, _nextId++);
        _items.Add(entity);
    }

    public void Update(T entity)
    {
        int index = _items.FindIndex(item => _getId(item) == _getId(entity));
        if (index >= 0) _items[index] = entity;
    }

    public void Delete(int id)
    {
        _items.RemoveAll(item => _getId(item) == id);
    }
}

/// <summary>Ready-made fakes for the two entities of the app.</summary>
public static class FakeRepositories
{
    public static InMemoryRepository<Subject> Subjects()
    {
        return new InMemoryRepository<Subject>(subject => subject.Id, (subject, id) => subject.Id = id);
    }

    public static InMemoryRepository<Document> Documents()
    {
        return new InMemoryRepository<Document>(document => document.Id, (document, id) => document.Id = id);
    }
}
