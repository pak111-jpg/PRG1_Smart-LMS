using SchulApp.DataAccess;

namespace SchulApp.Tests.Fakes;

/// <summary>
/// Stand-in for the database initializer: instead of running migrations it only
/// counts how often it was called.
/// </summary>
public class FakeDbInitializer : IDbInitializer
{
    public int CallCount { get; private set; }

    public void Initialize()
    {
        CallCount++;
    }
}
