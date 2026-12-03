using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

public class DocumentServiceTests
{
    private const int SubjectId = 1;

    [Fact]
    public void Add_ValidInputs_SavesOpenDocument()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        var dueDate = new DateTime(2030, 5, 17);

        // Act
        var document = service.Add("Serie 1", DocumentTypes.Project, null, dueDate, SubjectId);

        // Assert
        var saved = repository.GetById(document.Id);
        Assert.True(saved != null, "The document was not saved");
        Assert.Equal("Serie 1", saved!.Title);
        Assert.Equal(DocumentTypes.Project, saved.Type);
        Assert.Equal("2030-05-17", saved.DueDate);
        Assert.Equal(SubjectId, saved.SubjectId);
        Assert.False(saved.IsSubmitted, "A new document must not already be submitted");
    }

    [Fact]
    public void Add_WithoutType_UsesDefaultType()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());

        // Act
        var document = service.Add("Serie 1", null, null, null, SubjectId);

        // Assert
        Assert.Equal(DocumentTypes.Default, document.Type);
    }

    [Fact]
    public void Add_EmptyTitle_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("  ", DocumentTypes.Assignment, null, null, SubjectId));
        Assert.True(repository.GetAll().Count == 0, "A document was saved despite the empty title");
    }

    [Fact]
    public void ToggleSubmission_OpenDocument_BecomesSubmittedAndReturnsTrue()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        var document = service.Add("Serie 1", null, null, null, SubjectId);

        // Act
        bool isNowSubmitted = service.ToggleSubmission(document);

        // Assert
        Assert.True(isNowSubmitted, "The open document was not reported as submitted");
        Assert.True(repository.GetById(document.Id)!.IsSubmitted, "The new status was not saved");
    }

    [Fact]
    public void ToggleSubmission_SubmittedDocument_BecomesOpenAgainAndReturnsFalse()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        int documentId = service.Add("Serie 1", null, null, null, SubjectId).Id;
        service.MarkAsSubmitted(documentId);
        var submittedDocument = service.GetBySubject(SubjectId).Single();

        // Act
        bool isNowSubmitted = service.ToggleSubmission(submittedDocument);

        // Assert
        Assert.False(isNowSubmitted, "The submitted document was not reported as open");
        Assert.False(repository.GetById(documentId)!.IsSubmitted, "The new status was not saved");
    }

    [Fact]
    public void MarkAsSubmitted_NonExistingDocument_ChangesNothing()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        int documentId = service.Add("Serie 1", null, null, null, SubjectId).Id;
        int unknownId = 999;

        // Act
        service.MarkAsSubmitted(unknownId);

        // Assert
        Assert.False(repository.GetById(documentId)!.IsSubmitted, "Another document was wrongly marked as submitted");
    }

    [Fact]
    public void GetOpenDueDates_SubmittedDocument_DropsOutOfTheDueDateOverview()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        var tomorrow = DateTime.Today.AddDays(1);
        int submittedId = service.Add("Abgegeben", null, null, tomorrow, SubjectId).Id;
        service.Add("Offen", null, null, tomorrow, SubjectId);
        service.Add("Ohne Frist", null, null, null, SubjectId);
        service.MarkAsSubmitted(submittedId);

        // Act
        var dueDates = service.GetOpenDueDates();

        // Assert
        Assert.Equal("Offen", dueDates.Single().Title);
    }

    [Fact]
    public void CountOverdue_MixedList_CountsOnlyOpenDocumentsWithPastDueDate()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        var yesterday = DateTime.Today.AddDays(-1);
        var tomorrow = DateTime.Today.AddDays(1);
        service.Add("Überfällig", null, null, yesterday, SubjectId);
        service.Add("Noch Zeit", null, null, tomorrow, SubjectId);
        service.Add("Ohne Frist", null, null, null, SubjectId);
        int submittedId = service.Add("Abgegeben", null, null, yesterday, SubjectId).Id;
        service.MarkAsSubmitted(submittedId);
        var documents = service.GetBySubject(SubjectId);

        // Act
        int overdueCount = service.CountOverdue(documents);
        int openCount = service.CountOpen(documents);

        // Assert
        Assert.Equal(1, overdueCount);
        Assert.Equal(3, openCount);
    }

    [Fact]
    public void Delete_ExistingDocument_RemovesItFromRepository()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        int documentId = service.Add("Serie 1", null, null, null, SubjectId).Id;

        // Act
        service.Delete(documentId);

        // Assert
        Assert.True(repository.GetById(documentId) == null, "The document still exists after deleting");
    }
}
