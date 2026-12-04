namespace SchulApp.DataAccess;

/// <summary>
/// Contract for preparing the database at startup. The StartupService only knows
/// this interface - like the repositories - so its workflow can be tested without
/// a database.
/// </summary>
public interface IDbInitializer
{
    /// <summary>Creates the database or applies all migrations that are still missing.</summary>
    void Initialize();
}
