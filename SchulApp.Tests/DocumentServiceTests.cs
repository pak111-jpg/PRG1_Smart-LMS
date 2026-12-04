using SchulApp.Dtos;
using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

/// <summary>
/// Rules and workflows of the DocumentService - including the core process
/// "submit" and the due date overview. The repositories are in-memory fakes, so no
/// test needs a database.
/// </summary>
public class DocumentServiceTests
{
    private readonly InMemoryRepository<Document> _documents = FakeRepositories.Documents();
    private readonly InMemoryRepository<Subject> _subjects = FakeRepositories.Subjects();
    private readonly DocumentService _service;
    private readonly int _subjectId;

    public DocumentServiceTests()
    {
        _service = new DocumentService(_documents, _subjects);

        var subject = new Subject { Name = "MATHEMATIK" };
        _subjects.Add(subject);
        _subjectId = subject.Id;
    }

    [Fact]
    public void Add_ValidInputs_SavesOpenDocument()
    {
        // Act
        var document = _service.Add("Serie 1", DocumentTypes.Exam, null, new DateTime(2030, 5, 17), _subjectId);

        // Assert
        var saved = _documents.GetById(document.Id);
        Assert.NotNull(saved);
        Assert.Equal("Serie 1", saved.Title);
        Assert.Equal(DocumentTypes.Exam, saved.Type);
        Assert.Equal("2030-05-17", saved.DueDate);
        Assert.Equal(_subjectId, saved.SubjectId);
        Assert.False(saved.IsSubmitted, "A new document must not already be submitted");
    }

    [Fact]
    public void Add_WithoutType_UsesDefaultType()
    {
        // Act
        var document = _service.Add("Serie 1", null, null, null, _subjectId);

        // Assert
        Assert.Equal(DocumentTypes.Default, document.Type);
    }

    [Fact]
    public void Add_EmptyTitle_ThrowsValidationException()
    {
        // Act + Assert
        var exception = Assert.Throws<ValidationException>(
            () => _service.Add("  ", DocumentTypes.Assignment, null, null, _subjectId));
        Assert.Equal(DocumentService.MessageTitleMissing, exception.Message);
        Assert.Empty(_documents.GetAll());
    }

    [Fact]
    public void Add_TitleTooLong_ThrowsValidationException()
    {
        // Arrange
        string tooLongTitle = new('x', DocumentService.MaxTitleLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Add(tooLongTitle, null, null, null, _subjectId));
        Assert.Empty(_documents.GetAll());
    }

    [Fact]
    public void Add_UnknownType_ThrowsValidationException()
    {
        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Add("Serie 1", "Kochrezept", null, null, _subjectId));
    }

    [Theory]
    [InlineData("Notizen")]
    [InlineData("Skript")]
    [InlineData("Projekt")]
    public void Add_RemovedType_ThrowsValidationException(string removedType)
    {
        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Add("Serie 1", removedType, null, null, _subjectId));
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2100, 1, 1)]
    public void Add_DueDateOutsidePlausibleRange_ThrowsValidationException(int year, int month, int day)
    {
        // Act + Assert
        Assert.Throws<ValidationException>(
            () => _service.Add("Serie 1", null, null, new DateTime(year, month, day), _subjectId));
        Assert.Empty(_documents.GetAll());
    }

    [Fact]
    public void Add_DueDateOnRangeLimits_IsAccepted()
    {
        // Act
        _service.Add("Früheste Frist", null, null, DocumentService.EarliestDueDate, _subjectId);
        _service.Add("Späteste Frist", null, null, DocumentService.LatestDueDate, _subjectId);

        // Assert
        Assert.Equal(2, _documents.GetAll().Count);
    }

    [Fact]
    public void Add_DueDateWithTime_StoresDateOnly()
    {
        // Act
        var document = _service.Add("Serie 1", null, null, new DateTime(2030, 5, 17, 14, 30, 0), _subjectId);

        // Assert
        Assert.Equal("2030-05-17", _documents.GetById(document.Id)!.DueDate);
    }

    [Fact]
    public void GetDocumentTypes_ReturnsOnlyAssignmentAndExam()
    {
        // Act
        var types = _service.GetDocumentTypes();

        // Assert
        Assert.Equal(new[] { DocumentTypes.Assignment, DocumentTypes.Exam }, types);
    }

    [Fact]
    public void GetForEdit_ExistingDocument_ReturnsRawValues()
    {
        // Arrange
        int documentId = _service.Add("Serie 1", DocumentTypes.Exam, @"C:\Schule\serie1.pdf",
            new DateTime(2030, 5, 17), _subjectId).Id;

        // Act
        DocumentEditDto values = _service.GetForEdit(documentId);

        // Assert
        Assert.Equal("Serie 1", values.Title);
        Assert.Equal(DocumentTypes.Exam, values.Type);
        Assert.Equal(@"C:\Schule\serie1.pdf", values.FilePath);
        Assert.Equal(new DateTime(2030, 5, 17), values.DueDate);
    }

    [Fact]
    public void GetForEdit_NonExistingDocument_ThrowsValidationException()
    {
        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => _service.GetForEdit(999));
        Assert.Equal(DocumentService.MessageDocumentNotFound, exception.Message);
    }

    [Fact]
    public void Update_ValidChanges_SavesThemAndKeepsStatusAndSubject()
    {
        // Arrange
        int documentId = _service.Add("Serie 1", DocumentTypes.Assignment, null, null, _subjectId).Id;
        _service.MarkAsSubmitted(documentId);
        var changes = new DocumentEditDto
        {
            Id = documentId,
            Title = "  Serie 1 (korrigiert) ",
            Type = DocumentTypes.Exam,
            FilePath = @"C:\Schule\serie1.pdf",
            DueDate = new DateTime(2030, 6, 1)
        };

        // Act
        _service.Update(changes);

        // Assert
        var saved = _documents.GetById(documentId)!;
        Assert.Equal("Serie 1 (korrigiert)", saved.Title);
        Assert.Equal(DocumentTypes.Exam, saved.Type);
        Assert.Equal(@"C:\Schule\serie1.pdf", saved.FilePath);
        Assert.Equal("2030-06-01", saved.DueDate);
        Assert.True(saved.IsSubmitted, "Editing must not reset the submission status");
        Assert.Equal(_subjectId, saved.SubjectId);
    }

    [Fact]
    public void Update_EmptyTitle_ThrowsAndKeepsOldValues()
    {
        // Arrange
        int documentId = _service.Add("Serie 1", null, null, new DateTime(2030, 5, 17), _subjectId).Id;
        DocumentEditDto changes = _service.GetForEdit(documentId);
        changes.Title = "   ";
        changes.DueDate = new DateTime(2030, 6, 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Update(changes));
        var saved = _documents.GetById(documentId)!;
        Assert.Equal("Serie 1", saved.Title);
        Assert.Equal("2030-05-17", saved.DueDate);
    }

    [Fact]
    public void Update_NonExistingDocument_ThrowsValidationException()
    {
        // Arrange
        var changes = new DocumentEditDto { Id = 999, Title = "Serie 1", Type = DocumentTypes.Assignment };

        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Update(changes));
    }

    [Fact]
    public void ToggleSubmission_OpenDocument_BecomesSubmitted()
    {
        // Arrange
        var document = _service.Add("Serie 1", null, null, null, _subjectId);

        // Act
        bool isNowSubmitted = _service.ToggleSubmission(document);

        // Assert
        Assert.True(isNowSubmitted, "The open document was not reported as submitted");
        Assert.True(_documents.GetById(document.Id)!.IsSubmitted, "The new status was not saved");
    }

    [Fact]
    public void ToggleSubmission_SubmittedDocument_BecomesOpenAgain()
    {
        // Arrange
        int documentId = _service.Add("Serie 1", null, null, null, _subjectId).Id;
        _service.MarkAsSubmitted(documentId);
        var submittedDocument = Assert.Single(_service.GetBySubject(_subjectId));

        // Act
        bool isNowSubmitted = _service.ToggleSubmission(submittedDocument);

        // Assert
        Assert.False(isNowSubmitted, "The submitted document was not reported as open");
        Assert.False(_documents.GetById(documentId)!.IsSubmitted, "The new status was not saved");
    }

    [Fact]
    public void ToggleSubmission_DeletedDocument_ThrowsValidationException()
    {
        // Arrange
        var document = _service.Add("Serie 1", null, null, null, _subjectId);
        _service.Delete(document.Id);

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => _service.ToggleSubmission(document));
        Assert.Equal(DocumentService.MessageDocumentNotFound, exception.Message);
    }

    [Fact]
    public void GetBySubject_MixedDocuments_OpenFirstThenByDueDateWithoutDueDateLast()
    {
        // Arrange
        var subject = new Subject { Name = "DEUTSCH" };
        _subjects.Add(subject);
        _service.Add("Ohne Frist", null, null, null, _subjectId);
        int submittedId = _service.Add("Abgegeben", null, null, new DateTime(2030, 1, 2), _subjectId).Id;
        _service.Add("Später", null, null, new DateTime(2030, 3, 1), _subjectId);
        _service.Add("Bald", null, null, new DateTime(2030, 1, 5), _subjectId);
        _service.Add("Anderes Fach", null, null, new DateTime(2030, 1, 1), subject.Id);
        _service.MarkAsSubmitted(submittedId);

        // Act
        var titles = _service.GetBySubject(_subjectId).Select(document => document.Title);

        // Assert
        Assert.Equal(new[] { "Bald", "Später", "Ohne Frist", "Abgegeben" }, titles);
    }

    [Fact]
    public void GetOpenDueDates_MixedDocuments_ShowsOnlyOpenOnesWithDueDateAndSubjectName()
    {
        // Arrange
        var subject = new Subject { Name = "DEUTSCH" };
        _subjects.Add(subject);
        _service.Add("Serie 3", null, null, new DateTime(2030, 1, 9), _subjectId);
        _service.Add("Aufsatz", null, null, new DateTime(2030, 1, 3), subject.Id);
        _service.Add("Ohne Frist", null, null, null, _subjectId);
        int submittedId = _service.Add("Abgegeben", null, null, new DateTime(2030, 1, 1), _subjectId).Id;
        _service.MarkAsSubmitted(submittedId);

        // Act
        var dueDates = _service.GetOpenDueDates();

        // Assert
        Assert.Equal(new[] { "Aufsatz", "Serie 3" }, dueDates.Select(document => document.Title));
        Assert.Equal(new[] { "DEUTSCH", "MATHEMATIK" }, dueDates.Select(document => document.SubjectName));
    }

    [Fact]
    public void GetOpenDueDates_ManyDocuments_LoadsEachTableOnlyOnce()
    {
        // Arrange: 30 documents in three subjects - with lazy loading this would be 1 + 30 queries.
        for (int i = 1; i <= 3; i++)
        {
            var subject = new Subject { Name = $"FACH {i}" };
            _subjects.Add(subject);
            for (int day = 1; day <= 10; day++)
                _service.Add($"Dokument {i}-{day}", null, null, new DateTime(2030, 1, day), subject.Id);
        }
        _documents.ResetQueryCount();
        _subjects.ResetQueryCount();

        // Act
        var dueDates = _service.GetOpenDueDates();

        // Assert: no N+1 - one query per table, no matter how many documents.
        Assert.Equal(30, dueDates.Count);
        Assert.All(dueDates, document => Assert.StartsWith("FACH", document.SubjectName));
        Assert.Equal(1, _documents.QueryCount);
        Assert.Equal(1, _subjects.QueryCount);
    }

    [Fact]
    public void GetFilePathToOpen_NoFileLinked_ThrowsValidationException()
    {
        // Arrange
        int documentId = _service.Add("Serie 1", null, null, null, _subjectId).Id;

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => _service.GetFilePathToOpen(documentId));
        Assert.Equal(DocumentService.MessageNoFileLinked, exception.Message);
    }

    [Fact]
    public void GetFilePathToOpen_FileWasDeleted_ThrowsValidationException()
    {
        // Arrange
        string missingFile = Path.Combine(Path.GetTempPath(), $"schulapp-{Guid.NewGuid()}.pdf");
        int documentId = _service.Add("Serie 1", null, missingFile, null, _subjectId).Id;

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => _service.GetFilePathToOpen(documentId));
        Assert.Contains("wurde nicht gefunden", exception.Message);
    }

    [Fact]
    public void GetFilePathToOpen_ExistingFile_ReturnsPath()
    {
        // Arrange
        string existingFile = Path.GetTempFileName();
        try
        {
            int documentId = _service.Add("Serie 1", null, existingFile, null, _subjectId).Id;

            // Act
            string filePath = _service.GetFilePathToOpen(documentId);

            // Assert
            Assert.Equal(existingFile, filePath);
        }
        finally
        {
            File.Delete(existingFile);
        }
    }

    [Fact]
    public void CountOpen_MixedList_CountsOnlyDocumentsNotSubmitted()
    {
        // Arrange
        var documents = new List<DocumentDto>
        {
            new() { Title = "Offen 1", IsSubmitted = false },
            new() { Title = "Offen 2", IsSubmitted = false },
            new() { Title = "Abgegeben", IsSubmitted = true }
        };

        // Act
        int openCount = _service.CountOpen(documents);

        // Assert
        Assert.Equal(2, openCount);
    }

    [Fact]
    public void CountOverdue_MixedList_CountsOnlyOverdueDocuments()
    {
        // Arrange
        var documents = new List<DocumentDto>
        {
            new() { Title = "Überfällig", IsOverdue = true },
            new() { Title = "Noch Zeit", IsOverdue = false },
            new() { Title = "Ohne Frist", IsOverdue = false }
        };

        // Act
        int overdueCount = _service.CountOverdue(documents);

        // Assert
        Assert.Equal(1, overdueCount);
    }
}
