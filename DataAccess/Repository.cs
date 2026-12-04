using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace SchulApp.DataAccess;

/// <summary>
/// Generic base class: implements IRepository&lt;T&gt; once with EF Core for every
/// entity. SubjectRepository and DocumentRepository inherit from it and only add
/// what is specific to their entity. A third entity gets all operations with a
/// one-line class.
/// Every method creates its own short-lived context and disposes it with using.
/// </summary>
public class Repository<T> : IRepository<T> where T : class
{
    /// <summary>
    /// AsNoTracking: the context is disposed right after the query, so EF Core does
    /// not need to track the loaded objects.
    /// </summary>
    public virtual List<T> GetAll()
    {
        using var context = new AppDbContext();
        return context.Set<T>().AsNoTracking().ToList();
    }

    public T? GetById(int id)
    {
        using var context = new AppDbContext();
        return context.Set<T>().Find(id);
    }

    public List<T> Find(Expression<Func<T, bool>> filter)
    {
        using var context = new AppDbContext();
        return context.Set<T>().AsNoTracking().Where(filter).ToList();
    }

    public virtual void Add(T entity)
    {
        using var context = new AppDbContext();
        context.Set<T>().Add(entity);

        // On save, EF Core writes the new id directly into the entity.
        context.SaveChanges();
    }

    public virtual void Update(T entity)
    {
        using var context = new AppDbContext();

        // Mark only this one entity as modified - navigation properties that the
        // service may have filled are not saved.
        context.Entry(entity).State = EntityState.Modified;
        context.SaveChanges();
    }

    /// <summary>Deleting an entry that no longer exists is not an error: the goal is reached.</summary>
    public void Delete(int id)
    {
        using var context = new AppDbContext();
        var entity = context.Set<T>().Find(id);
        if (entity == null) return;

        context.Set<T>().Remove(entity);
        context.SaveChanges();
    }
}
