using SchulApp.DataAccess;
using SchulApp.Dtos;
using SchulApp.Models;
using SchulApp.Services;

namespace SchulApp.Tests;

/// <summary>
/// Tests for the rules of the DocumentService that are decided before anything is
/// saved or loaded. None of these tests reaches the database: the service rejects
/// the input before it calls the repository, or the method only calculates.
/// </summary>
public class DocumentServiceTests
{
    private const int SubjectId = 1;

    [Fact]
    public void Add_EmptyTitle_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(
            () => service.Add("  ", DocumentTypes.Assignment, null, null, SubjectId));
        Assert.Equal(DocumentService.MessageTitleMissing, exception.Message);
    }

    [Fact]
    public void Add_TitleTooLong_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());
        string tooLongTitle = new('x', DocumentService.MaxTitleLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add(tooLongTitle, null, null, null, SubjectId));
    }

    [Fact]
    public void Add_UnknownType_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("Serie 1", "Kochrezept", null, null, SubjectId));
    }

    [Theory]
    [InlineData("Notizen")]
    [InlineData("Skript")]
    [InlineData("Projekt")]
    public void Add_RemovedType_ThrowsValidationException(string removedType)
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("Serie 1", removedType, null, null, SubjectId));
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2100, 1, 1)]
    public void Add_DueDateOutsidePlausibleRange_ThrowsValidationException(int year, int month, int day)
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());

        // Act + Assert
        Assert.Throws<ValidationException>(
            () => service.Add("Serie 1", null, null, new DateTime(year, month, day), SubjectId));
    }

    [Fact]
    public void GetDocumentTypes_ReturnsOnlyAssignmentAndExam()
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());

        // Act
        var types = service.GetDocumentTypes();

        // Assert
        Assert.Equal(new[] { DocumentTypes.Assignment, DocumentTypes.Exam }, types);
    }

    [Fact]
    public void CountOpen_MixedList_CountsOnlyDocumentsNotSubmitted()
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());
        var documents = new List<DocumentDto>
        {
            new() { Title = "Offen 1", IsSubmitted = false },
            new() { Title = "Offen 2", IsSubmitted = false },
            new() { Title = "Abgegeben", IsSubmitted = true }
        };

        // Act
        int openCount = service.CountOpen(documents);

        // Assert
        Assert.Equal(2, openCount);
    }

    [Fact]
    public void CountOverdue_MixedList_CountsOnlyOverdueDocuments()
    {
        // Arrange
        var service = new DocumentService(new DocumentRepository(), new SubjectRepository());
        var documents = new List<DocumentDto>
        {
            new() { Title = "Überfällig", IsOverdue = true },
            new() { Title = "Noch Zeit", IsOverdue = false },
            new() { Title = "Ohne Frist", IsOverdue = false }
        };

        // Act
        int overdueCount = service.CountOverdue(documents);

        // Assert
        Assert.Equal(1, overdueCount);
    }
}
