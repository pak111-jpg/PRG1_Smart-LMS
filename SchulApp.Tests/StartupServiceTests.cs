using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

/// <summary>
/// The sample data of the first start. Initialize() itself is not tested here,
/// because it prepares the real database file.
/// </summary>
public class StartupServiceTests
{
    [Fact]
    public void CreateSampleData_EmptyDatabase_CreatesSubjectsAndDocuments()
    {
        // Arrange
        var subjectRepository = new FakeSubjectRepository();
        var documentRepository = new FakeDocumentRepository();
        var service = new StartupService(subjectRepository, documentRepository);

        // Act
        service.CreateSampleData();

        // Assert
        Assert.Equal(3, subjectRepository.GetAll().Count);
        Assert.Equal(5, documentRepository.GetAll().Count);
    }

    [Fact]
    public void CreateSampleData_CalledTwice_CreatesSampleDataOnlyOnce()
    {
        // Arrange
        var subjectRepository = new FakeSubjectRepository();
        var documentRepository = new FakeDocumentRepository();
        var service = new StartupService(subjectRepository, documentRepository);

        // Act
        service.CreateSampleData();
        service.CreateSampleData();

        // Assert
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
        var service = new StartupService(subjectRepository, documentRepository);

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
        var service = new StartupService(subjectRepository, documentRepository);

        // Act
        service.CreateSampleData();

        // Assert
        var subjectIds = subjectRepository.GetAll().Select(subject => subject.Id).ToList();
        Assert.All(documentRepository.GetAll(),
            document => Assert.Contains(document.SubjectId, subjectIds));
    }
}
