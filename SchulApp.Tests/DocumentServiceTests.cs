using SchulApp.Dtos;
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
        var document = service.Add("Serie 1", DocumentTypes.Exam, null, dueDate, SubjectId);

        // Assert
        var saved = repository.GetById(document.Id);
        Assert.NotNull(saved);
        Assert.Equal("Serie 1", saved.Title);
        Assert.Equal(DocumentTypes.Exam, saved.Type);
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
        var exception = Assert.Throws<ValidationException>(
            () => service.Add("  ", DocumentTypes.Assignment, null, null, SubjectId));
        Assert.Equal(DocumentService.MessageTitleMissing, exception.Message);
        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void Add_TitleTooLong_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        string tooLongTitle = new('x', DocumentService.MaxTitleLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add(tooLongTitle, null, null, null, SubjectId));
        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void Add_UnknownType_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("Serie 1", "Kochrezept", null, null, SubjectId));
        Assert.Empty(repository.GetAll());
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2100, 1, 1)]
    public void Add_DueDateOutsidePlausibleRange_ThrowsValidationException(int year, int month, int day)
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);

        // Act + Assert
        Assert.Throws<ValidationException>(
            () => service.Add("Serie 1", null, null, new DateTime(year, month, day), SubjectId));
        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void Add_DueDateOnRangeLimits_IsAccepted()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);

        // Act
        service.Add("Früheste Frist", null, null, DocumentService.EarliestDueDate, SubjectId);
        service.Add("Späteste Frist", null, null, DocumentService.LatestDueDate, SubjectId);

        // Assert
        Assert.Equal(2, repository.GetAll().Count);
    }

    [Fact]
    public void Add_DueDateWithTime_StoresDateOnly()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);

        // Act
        var document = service.Add("Serie 1", null, null, new DateTime(2030, 5, 17, 14, 30, 0), SubjectId);

        // Assert
        Assert.Equal("2030-05-17", repository.GetById(document.Id)!.DueDate);
    }

    [Fact]
    public void Add_BlankFilePath_StoresNoFile()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);

        // Act
        var document = service.Add("Serie 1", null, "   ", null, SubjectId);

        // Assert
        Assert.Null(repository.GetById(document.Id)!.FilePath);
        Assert.Equal(DisplayTexts.NoValue, document.FileDisplay);
    }

    [Fact]
    public void GetForEdit_ExistingDocument_ReturnsRawValues()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        int documentId = service.Add("Serie 1", DocumentTypes.Exam, @"C:\Schule\serie1.pdf",
            new DateTime(2030, 5, 17), SubjectId).Id;

        // Act
        DocumentEditDto values = service.GetForEdit(documentId);

        // Assert
        Assert.Equal(documentId, values.Id);
        Assert.Equal("Serie 1", values.Title);
        Assert.Equal(DocumentTypes.Exam, values.Type);
        Assert.Equal(@"C:\Schule\serie1.pdf", values.FilePath);
        Assert.Equal(new DateTime(2030, 5, 17), values.DueDate);
    }

    [Fact]
    public void GetForEdit_NonExistingDocument_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.GetForEdit(999));
        Assert.Equal(DocumentService.MessageDocumentNotFound, exception.Message);
    }

    [Fact]
    public void Update_ValidChanges_SavesThemAndKeepsStatusAndSubject()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        int documentId = service.Add("Serie 1", DocumentTypes.Assignment, null, null, SubjectId).Id;
        service.MarkAsSubmitted(documentId);
        var changes = new DocumentEditDto
        {
            Id = documentId,
            Title = "  Serie 1 (korrigiert) ",
            Type = DocumentTypes.Exam,
            FilePath = @"C:\Schule\serie1.pdf",
            DueDate = new DateTime(2030, 6, 1)
        };

        // Act
        DocumentDto result = service.Update(changes);

        // Assert
        var saved = repository.GetById(documentId)!;
        Assert.Equal("Serie 1 (korrigiert)", saved.Title);
        Assert.Equal(DocumentTypes.Exam, saved.Type);
        Assert.Equal(@"C:\Schule\serie1.pdf", saved.FilePath);
        Assert.Equal("2030-06-01", saved.DueDate);
        Assert.True(saved.IsSubmitted, "Editing must not reset the submission status");
        Assert.Equal(SubjectId, saved.SubjectId);
        Assert.Equal("Serie 1 (korrigiert)", result.Title);
    }

    [Fact]
    public void Update_RemoveDueDate_StoresNoDueDate()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        int documentId = service.Add("Serie 1", null, null, new DateTime(2030, 5, 17), SubjectId).Id;
        DocumentEditDto changes = service.GetForEdit(documentId);
        changes.DueDate = null;

        // Act
        service.Update(changes);

        // Assert
        Assert.Null(repository.GetById(documentId)!.DueDate);
    }

    [Fact]
    public void Update_EmptyTitle_ThrowsAndKeepsOldValues()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        int documentId = service.Add("Serie 1", null, null, null, SubjectId).Id;
        DocumentEditDto changes = service.GetForEdit(documentId);
        changes.Title = "   ";

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Update(changes));
        Assert.Equal("Serie 1", repository.GetById(documentId)!.Title);
    }

    [Fact]
    public void Update_NonExistingDocument_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        var changes = new DocumentEditDto { Id = 999, Title = "Serie 1", Type = DocumentTypes.Assignment };

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Update(changes));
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
    public void ToggleSubmission_DeletedDocument_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        var document = service.Add("Serie 1", null, null, null, SubjectId);
        service.Delete(document.Id);

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.ToggleSubmission(document));
        Assert.Equal(DocumentService.MessageDocumentNotFound, exception.Message);
    }

    [Fact]
    public void MarkAsSubmitted_NonExistingDocument_ThrowsAndChangesNothing()
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);
        int documentId = service.Add("Serie 1", null, null, null, SubjectId).Id;
        int unknownId = 999;

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.MarkAsSubmitted(unknownId));
        Assert.False(repository.GetById(documentId)!.IsSubmitted, "Another document was wrongly marked as submitted");
    }

    [Fact]
    public void GetOpenDueDates_SubmittedDocument_IsMappedWithoutSubmittedOnes()
    {
        // Arrange: the filtering itself happens in the repository (tested in
        // DocumentRepositoryTests against SQLite); here only the mapping is checked.
        var service = new DocumentService(new FakeDocumentRepository());
        var tomorrow = DateTime.Today.AddDays(1);
        int submittedId = service.Add("Abgegeben", null, null, tomorrow, SubjectId).Id;
        service.Add("Offen", null, null, tomorrow, SubjectId);
        service.MarkAsSubmitted(submittedId);

        // Act
        var dueDates = service.GetOpenDueDates();

        // Assert
        var dueDate = Assert.Single(dueDates);
        Assert.Equal("Offen", dueDate.Title);
        Assert.Equal("morgen fällig", dueDate.RemainingText);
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
        Assert.Null(repository.GetById(documentId));
    }

    [Fact]
    public void GetDocumentTypes_ReturnsOnlyAssignmentAndExam()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());

        // Act
        var types = service.GetDocumentTypes();

        // Assert
        Assert.Equal(new[] { DocumentTypes.Assignment, DocumentTypes.Exam }, types);
    }

    [Theory]
    [InlineData("Notizen")]
    [InlineData("Skript")]
    [InlineData("Projekt")]
    public void Add_RemovedType_ThrowsValidationException(string removedType)
    {
        // Arrange
        var repository = new FakeDocumentRepository();
        var service = new DocumentService(repository);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("Serie 1", removedType, null, null, SubjectId));
        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void GetFilePathToOpen_ExistingFile_ReturnsFullPath()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        string filePath = Path.GetTempFileName();
        try
        {
            int documentId = service.Add("Serie 1", null, filePath, null, SubjectId).Id;

            // Act
            string pathToOpen = service.GetFilePathToOpen(documentId);

            // Assert
            Assert.Equal(filePath, pathToOpen);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public void GetFilePathToOpen_DocumentWithoutFile_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        int documentId = service.Add("Serie 1", null, null, null, SubjectId).Id;

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.GetFilePathToOpen(documentId));
        Assert.Equal(DocumentService.MessageNoFileLinked, exception.Message);
    }

    [Fact]
    public void GetFilePathToOpen_FileNoLongerExists_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        string missingFile = Path.Combine(Path.GetTempPath(), $"schulapp-{Guid.NewGuid()}.pdf");
        int documentId = service.Add("Serie 1", null, missingFile, null, SubjectId).Id;

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.GetFilePathToOpen(documentId));
        Assert.Contains(missingFile, exception.Message);
    }

    [Fact]
    public void GetFilePathToOpen_NonExistingDocument_ThrowsValidationException()
    {
        // Arrange
        var service = new DocumentService(new FakeDocumentRepository());
        int unknownId = 999;

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.GetFilePathToOpen(unknownId));
        Assert.Equal(DocumentService.MessageDocumentNotFound, exception.Message);
    }
}
