using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

/// <summary>
/// Rules and workflow of the SubjectService. The repositories are in-memory fakes,
/// so no test needs a database.
/// </summary>
public class SubjectServiceTests
{
    private readonly InMemoryRepository<Subject> _subjects = FakeRepositories.Subjects();
    private readonly InMemoryRepository<Document> _documents = FakeRepositories.Documents();
    private readonly SubjectService _service;

    public SubjectServiceTests()
    {
        _service = new SubjectService(_subjects, _documents);
    }

    [Fact]
    public void Add_ValidName_SavesSubjectInUpperCase()
    {
        // Act
        int subjectId = _service.Add("Mathematik", "T. Muster");

        // Assert
        var saved = _subjects.GetById(subjectId);
        Assert.NotNull(saved);
        Assert.Equal("MATHEMATIK", saved.Name);
        Assert.Equal("T. Muster", saved.Teacher);
    }

    [Fact]
    public void Add_TextsWithSurroundingSpaces_AreTrimmed()
    {
        // Act
        int subjectId = _service.Add("  Mathe  ", "  T. Muster ");

        // Assert
        var saved = _subjects.GetById(subjectId)!;
        Assert.Equal("MATHE", saved.Name);
        Assert.Equal("T. Muster", saved.Teacher);
    }

    [Fact]
    public void Add_WithoutTeacher_SavesEmptyTeacher()
    {
        // Act
        int subjectId = _service.Add("Mathematik", null);

        // Assert
        Assert.Equal(string.Empty, _subjects.GetById(subjectId)!.Teacher);
    }

    [Fact]
    public void Add_EmptyName_ThrowsValidationException()
    {
        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => _service.Add("   ", "T. Muster"));
        Assert.Equal(SubjectService.MessageNameMissing, exception.Message);
        Assert.Empty(_subjects.GetAll());
    }

    [Fact]
    public void Add_NameWithMaximumLength_IsAccepted()
    {
        // Arrange
        string longestName = new('A', SubjectService.MaxNameLength);

        // Act
        _service.Add(longestName, string.Empty);

        // Assert
        Assert.Single(_subjects.GetAll());
    }

    [Fact]
    public void Add_NameTooLong_ThrowsValidationException()
    {
        // Arrange
        string tooLongName = new('A', SubjectService.MaxNameLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Add(tooLongName, string.Empty));
        Assert.Empty(_subjects.GetAll());
    }

    [Fact]
    public void Add_TeacherTooLong_ThrowsValidationException()
    {
        // Arrange
        string tooLongTeacher = new('B', SubjectService.MaxTeacherLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Add("Mathematik", tooLongTeacher));
        Assert.Empty(_subjects.GetAll());
    }

    [Theory]
    [InlineData("Mathe", "mathe")]
    [InlineData("Mathe", " MATHE ")]
    [InlineData("Französisch", "FRANZÖSISCH")]
    public void Add_SameNameInOtherSpelling_ThrowsAndSavesNothing(string existingName, string newName)
    {
        // Arrange
        _service.Add(existingName, "T. Muster");

        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Add(newName, "A. Andere"));
        Assert.Single(_subjects.GetAll());
    }

    [Fact]
    public void Update_ValidInputs_ChangesNameAndTeacher()
    {
        // Arrange
        int subjectId = _service.Add("Mathe", "T. Muster");

        // Act
        _service.Update(subjectId, "Mathematik", "A. Andere");

        // Assert
        var saved = _subjects.GetById(subjectId)!;
        Assert.Equal("MATHEMATIK", saved.Name);
        Assert.Equal("A. Andere", saved.Teacher);
    }

    [Fact]
    public void Update_OwnNameInOtherSpelling_IsAllowed()
    {
        // Arrange
        int subjectId = _service.Add("Mathematik", "T. Muster");

        // Act
        _service.Update(subjectId, "mathematik", "A. Andere");

        // Assert
        Assert.Equal("A. Andere", _subjects.GetById(subjectId)!.Teacher);
    }

    [Fact]
    public void Update_NameOfAnotherSubject_ThrowsAndKeepsOldName()
    {
        // Arrange
        _service.Add("Mathematik", "T. Muster");
        int germanId = _service.Add("Deutsch", "A. Andere");

        // Act + Assert
        Assert.Throws<ValidationException>(() => _service.Update(germanId, "mathematik", "A. Andere"));
        Assert.Equal("DEUTSCH", _subjects.GetById(germanId)!.Name);
    }

    [Fact]
    public void Update_NonExistingSubject_ThrowsValidationException()
    {
        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => _service.Update(999, "Mathematik", ""));
        Assert.Equal(SubjectService.MessageSubjectNotFound, exception.Message);
    }

    [Fact]
    public void GetAll_SubjectWithOpenAndSubmittedDocuments_CountsBoth()
    {
        // Arrange
        int subjectId = _service.Add("Mathematik", "T. Muster");
        int otherSubjectId = _service.Add("Deutsch", "A. Andere");
        _documents.Add(new Document { Title = "Serie 1", SubjectId = subjectId, IsSubmitted = true });
        _documents.Add(new Document { Title = "Serie 2", SubjectId = subjectId });
        _documents.Add(new Document { Title = "Serie 3", SubjectId = subjectId });
        _documents.Add(new Document { Title = "Aufsatz", SubjectId = otherSubjectId });

        // Act
        var subject = _service.GetAll().Single(dto => dto.Id == subjectId);

        // Assert
        Assert.Equal(3, subject.DocumentCount);
        Assert.Equal(2, subject.OpenCount);
        Assert.Equal("3 Dokumente", subject.DocumentsDisplay);
        Assert.Equal(" · 2 offen", subject.OpenDisplay);
    }

    [Fact]
    public void GetAll_ManySubjects_LoadsEachTableOnlyOnce()
    {
        // Arrange: 10 subjects with 3 documents each.
        for (int i = 1; i <= 10; i++)
        {
            int subjectId = _service.Add($"Fach {i}", null);
            for (int j = 1; j <= 3; j++)
                _documents.Add(new Document { Title = $"Dokument {j}", SubjectId = subjectId });
        }
        _subjects.ResetQueryCount();
        _documents.ResetQueryCount();

        // Act
        var subjects = _service.GetAll();

        // Assert: no N+1 - the documents are not loaded per subject.
        Assert.Equal(10, subjects.Count);
        Assert.All(subjects, subject => Assert.Equal(3, subject.DocumentCount));
        Assert.Equal(1, _subjects.QueryCount);
        Assert.Equal(1, _documents.QueryCount);
    }

    [Fact]
    public void GetAll_SubjectWithoutTeacherAndDocuments_ShowsPlaceholders()
    {
        // Arrange
        _service.Add("Mathematik", null);

        // Act
        var subject = Assert.Single(_service.GetAll());

        // Assert
        Assert.Equal(SubjectMapper.TextNoTeacher, subject.TeacherDisplay);
        Assert.Equal("0 Dokumente", subject.DocumentsDisplay);
        Assert.Equal(string.Empty, subject.OpenDisplay);
    }

    [Fact]
    public void Delete_ExistingSubject_RemovesIt()
    {
        // Arrange
        int subjectId = _service.Add("Mathematik", "T. Muster");

        // Act
        _service.Delete(subjectId);

        // Assert
        Assert.Null(_subjects.GetById(subjectId));
    }
}
