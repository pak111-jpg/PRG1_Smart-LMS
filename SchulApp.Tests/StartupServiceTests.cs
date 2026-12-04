using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

/// <summary>
/// The startup workflow. Testable without a database because the StartupService
/// gets the database initializer as an interface instead of creating it itself.
/// </summary>
public class StartupServiceTests
{
    private readonly FakeDbInitializer _dbInitializer = new();
    private readonly InMemoryRepository<Subject> _subjects = FakeRepositories.Subjects();
    private readonly InMemoryRepository<Document> _documents = FakeRepositories.Documents();
    private readonly StartupService _service;

    public StartupServiceTests()
    {
        _service = new StartupService(_dbInitializer, _subjects, _documents);
    }

    [Fact]
    public void Initialize_EmptyDatabase_PreparesDatabaseAndCreatesSampleData()
    {
        // Act
        _service.Initialize();

        // Assert
        Assert.Equal(1, _dbInitializer.CallCount);
        Assert.Equal(3, _subjects.GetAll().Count);
        Assert.Equal(5, _documents.GetAll().Count);
    }

    [Fact]
    public void Initialize_CalledTwice_CreatesSampleDataOnlyOnce()
    {
        // Act
        _service.Initialize();
        _service.Initialize();

        // Assert
        Assert.Equal(2, _dbInitializer.CallCount);
        Assert.Equal(3, _subjects.GetAll().Count);
        Assert.Equal(5, _documents.GetAll().Count);
    }

    [Fact]
    public void CreateSampleData_SubjectAlreadyExists_CreatesNothing()
    {
        // Arrange
        _subjects.Add(new Subject { Name = "EIGENES FACH" });

        // Act
        _service.CreateSampleData();

        // Assert
        Assert.Single(_subjects.GetAll());
        Assert.Empty(_documents.GetAll());
    }

    [Fact]
    public void CreateSampleData_EmptyDatabase_LinksEveryDocumentToASampleSubject()
    {
        // Act
        _service.CreateSampleData();

        // Assert
        var subjectIds = _subjects.GetAll().Select(subject => subject.Id).ToList();
        Assert.All(_documents.GetAll(), document => Assert.Contains(document.SubjectId, subjectIds));
    }
}
