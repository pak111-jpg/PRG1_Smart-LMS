using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

public class SubjectServiceTests
{
    [Fact]
    public void Add_ValidName_SavesSubjectInUpperCaseAndReturnsId()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);

        // Act
        int subjectId = service.Add("Mathematik", "T. Muster");

        // Assert
        var saved = repository.GetById(subjectId);
        Assert.NotNull(saved);
        Assert.Equal("MATHEMATIK", saved.Name);
        Assert.Equal("T. Muster", saved.Teacher);
    }

    [Fact]
    public void Add_NameWithSurroundingSpaces_SavesTrimmedName()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);

        // Act
        int subjectId = service.Add("  Mathematik  ", "  T. Muster ");

        // Assert
        var saved = repository.GetById(subjectId)!;
        Assert.Equal("MATHEMATIK", saved.Name);
        Assert.Equal("T. Muster", saved.Teacher);
    }

    [Fact]
    public void Add_NameWithUmlaut_SavesUmlautInUpperCase()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);

        // Act
        int subjectId = service.Add("Französisch", null);

        // Assert
        Assert.Equal("FRANZÖSISCH", repository.GetById(subjectId)!.Name);
    }

    [Fact]
    public void Add_WithoutTeacher_SavesEmptyTeacher()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);

        // Act
        int subjectId = service.Add("Mathematik", null);

        // Assert
        Assert.Equal(string.Empty, repository.GetById(subjectId)!.Teacher);
    }

    [Fact]
    public void Add_EmptyName_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.Add("   ", "T. Muster"));
        Assert.Equal(SubjectService.MessageNameMissing, exception.Message);
        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void Add_NameAlreadyExists_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        service.Add("Mathematik", "T. Muster");

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("mathematik", "A. Andere"));
        Assert.Single(repository.GetAll());
    }

    [Fact]
    public void Add_NameWithUmlautInOtherCase_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        service.Add("Französisch", "T. Muster");

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("FRANZÖSISCH", "A. Andere"));
        Assert.Single(repository.GetAll());
    }

    [Fact]
    public void Add_NameWithMaximumLength_IsAccepted()
    {
        // Arrange
        var service = new SubjectService(new FakeSubjectRepository());
        string longestName = new('A', SubjectService.MaxNameLength);

        // Act
        int subjectId = service.Add(longestName, string.Empty);

        // Assert
        Assert.True(subjectId > 0, "A name with exactly the maximum length must be accepted");
    }

    [Fact]
    public void Add_NameTooLong_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        string tooLongName = new('A', SubjectService.MaxNameLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add(tooLongName, string.Empty));
        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void Add_TeacherTooLong_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        string tooLongTeacher = new('B', SubjectService.MaxTeacherLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("Mathematik", tooLongTeacher));
        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void Update_ValidInputs_ChangesNameAndTeacher()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        int subjectId = service.Add("Mathe", "T. Muster");

        // Act
        service.Update(subjectId, "  Mathematik ", " A. Andere ");

        // Assert
        var saved = repository.GetById(subjectId)!;
        Assert.Equal("MATHEMATIK", saved.Name);
        Assert.Equal("A. Andere", saved.Teacher);
    }

    [Fact]
    public void Update_OwnNameInOtherCase_IsAllowed()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        int subjectId = service.Add("mathematik", "T. Muster");

        // Act
        service.Update(subjectId, "Mathematik", "A. Andere");

        // Assert
        var saved = repository.GetById(subjectId)!;
        Assert.Equal("MATHEMATIK", saved.Name);
        Assert.Equal("A. Andere", saved.Teacher);
    }

    [Fact]
    public void Update_NameOfAnotherSubject_ThrowsAndKeepsOldName()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        service.Add("Mathematik", "T. Muster");
        int germanId = service.Add("Deutsch", "A. Andere");

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Update(germanId, "MATHEMATIK", "A. Andere"));
        Assert.Equal("DEUTSCH", repository.GetById(germanId)!.Name);
    }

    [Fact]
    public void Update_EmptyName_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        int subjectId = service.Add("Mathematik", "T. Muster");

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Update(subjectId, "  ", "T. Muster"));
    }

    [Fact]
    public void Update_NonExistingSubject_ThrowsValidationException()
    {
        // Arrange
        var service = new SubjectService(new FakeSubjectRepository());
        int unknownId = 999;

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.Update(unknownId, "Mathematik", ""));
        Assert.Equal(SubjectService.MessageSubjectNotFound, exception.Message);
    }

    [Fact]
    public void Delete_ExistingSubject_RemovesItFromRepository()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        int subjectId = service.Add("Mathematik", "T. Muster");

        // Act
        service.Delete(subjectId);

        // Assert
        Assert.Null(repository.GetById(subjectId));
    }

    [Fact]
    public void GetAll_SubjectWithOpenAndSubmittedDocuments_CalculatesBothCounts()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        repository.Add(new Subject
        {
            Name = "Mathematik",
            Documents =
            {
                new Document { Title = "Serie 1", IsSubmitted = true },
                new Document { Title = "Serie 2", IsSubmitted = false },
                new Document { Title = "Serie 3", IsSubmitted = false }
            }
        });
        var service = new SubjectService(repository);

        // Act
        var subject = service.GetAll().Single();

        // Assert
        Assert.Equal(3, subject.DocumentCount);
        Assert.Equal(2, subject.OpenCount);
        Assert.Equal("3 Dokumente", subject.DocumentsDisplay);
        Assert.Equal(" · 2 offen", subject.OpenDisplay);
    }

    [Fact]
    public void GetAll_SubjectWithoutTeacherAndDocuments_ShowsPlaceholders()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        repository.Add(new Subject { Name = "Mathematik", Teacher = "" });
        var service = new SubjectService(repository);

        // Act
        var subject = service.GetAll().Single();

        // Assert
        Assert.Equal(SubjectMapper.TextNoTeacher, subject.TeacherDisplay);
        Assert.Equal("0 Dokumente", subject.DocumentsDisplay);
        Assert.Equal(string.Empty, subject.OpenDisplay);
    }
}
