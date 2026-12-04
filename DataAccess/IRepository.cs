using System.Linq.Expressions;

namespace SchulApp.DataAccess;

/// <summary>
/// Contract for the standard operations on any entity T.
/// The service layer works only against this interface, never against a concrete
/// repository class.
/// </summary>
public interface IRepository<T>
{
    List<T> GetAll();
    T? GetById(int id);

    /// <summary>
    /// All entities that match the filter. EF Core translates the filter into the
    /// WHERE clause of the SQL query - the database filters, not the service.
    /// </summary>
    List<T> Find(Expression<Func<T, bool>> filter);

    /// <summary>Saves the entity; afterwards its new id is set on the entity itself.</summary>
    void Add(T entity);

    void Update(T entity);
    void Delete(int id);
}
