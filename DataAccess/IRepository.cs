namespace SchulApp.DataAccess;

/// <summary>
/// Contract for the standard operations on any entity T.
/// The service layer works only against this interface (or the interfaces derived
/// from it), never against a concrete repository class.
/// </summary>
public interface IRepository<T>
{
    List<T> GetAll();
    T? GetById(int id);

    /// <summary>Saves the entity; afterwards its new id is set on the entity itself.</summary>
    void Add(T entity);

    void Update(T entity);
    void Delete(int id);
}
