using Microsoft.EntityFrameworkCore;

namespace SchulApp.DataAccess;

/// <summary>
/// Generic base class: implements the five standard methods of IRepository once
/// with EF Core. The concrete repository classes inherit from it and only add
/// what is specific to their entity.
/// One short-lived context per method, created by the context factory.
/// </summary>
public class Repository<T> : IRepository<T> where T : class
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public Repository(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>A new context for exactly one repository method - dispose it with using.</summary>
    protected AppDbContext CreateContext()
    {
        return _contextFactory.CreateDbContext();
    }

    /// <summary>
    /// AsNoTracking: the context is disposed right after the query, so EF Core does
    /// not need to track changes on the loaded objects.
    /// </summary>
    public virtual List<T> GetAll()
    {
        using var context = CreateContext();
        return context.Set<T>().AsNoTracking().ToList();
    }

    public virtual T? GetById(int id)
    {
        using var context = CreateContext();
        return context.Set<T>().Find(id);
    }

    public virtual void Add(T entity)
    {
        using var context = CreateContext();
        context.Set<T>().Add(entity);

        // On save, EF Core writes the new id directly into the entity.
        context.SaveChanges();
    }

    public virtual void Update(T entity)
    {
        using var context = CreateContext();

        // Mark only this one entity as modified - navigation properties that were
        // loaded along with it (e.g. Document.Subject) are not saved.
        context.Entry(entity).State = EntityState.Modified;
        context.SaveChanges();
    }

    public virtual void Delete(int id)
    {
        using var context = CreateContext();
        var entity = context.Set<T>().Find(id);
        if (entity == null) return;

        context.Set<T>().Remove(entity);
        context.SaveChanges();
    }
}
