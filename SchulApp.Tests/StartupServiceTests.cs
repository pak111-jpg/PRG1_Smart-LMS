using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

/// <summary>
/// The startup workflow. Testable without a database only since the StartupService
/// gets the database initializer as an interface instead of calling a static class.
/// </summary>
public class StartupServiceTests
{
    [Fact]
    public void Initialize_EmptyDatabase_PreparesDatabaseAndCreatesSampleData()
    {
        // Arrange
        var dbInitializer = new FakeDbInitializer();
        var subjectRepository = new FakeSubjectRepository();
        var documentRepository = new FakeDocumentRepository();
        var service = new StartupService(dbInitializer, subjectRepository, documentRepository);

        // Act
        service.Initialize();

        // Assert
        Assert.Equal(1, dbInitializer.CallCount);
        Assert.Equal(3, subjectRepository.GetAll().Count);
        Assert.Equal(5, documentRepository.GetAll().Count);
    }

    [Fact]
    public void Initialize_CalledTwice_CreatesSampleDataOnlyOnce()
    {
        // Arrange
        var dbInitializer = new FakeDbInitializer();
        var subjectRepository = new FakeSubjectRepository();
        var documentRepository = new FakeDocumentRepository();
        var service = new StartupService(dbInitializer, subjectRepository, documentRepository);

        // Act
        service.Initialize();
        service.Initialize();

        // Assert
        Assert.Equal(2, dbInitializer.CallCount);
        Assert.Equal(3, subjectRepository.GetAll().Count);
        Assert.Equal(5, documentRepository.GetAll().Count);
    }

    [Fact]
    public void CreateSampleData_SubjectAlreadyExists_CreatesNothing()
    {
        // Arrange
        var subjectRepository = new FakeSubjectRepository();
        subjectRepository.Add(new Subject { Name = "Eigenes Fach" });
        var documentRepository = new FakeDocumentRepository();
        var service = new StartupService(new FakeDbInitializer(), subjectRepository, documentRepository);

        // Act
        service.CreateSampleData();

        // Assert
        Assert.Single(subjectRepository.GetAll());
        Assert.Empty(documentRepository.GetAll());
    }

    [Fact]
    public void CreateSampleData_EmptyDatabase_LinksEveryDocumentToASampleSubject()
    {
        // Arrange
        var subjectRepository = new FakeSubjectRepository();
        var documentRepository = new FakeDocumentRepository();
        var service = new StartupService(new FakeDbInitializer(), subjectRepository, documentRepository);

        // Act
        service.CreateSampleData();

        // Assert
        var subjectIds = subjectRepository.GetAll().Select(subject => subject.Id).ToList();
        Assert.All(documentRepository.GetAll(),
            document => Assert.Contains(document.SubjectId, subjectIds));
    }
}
