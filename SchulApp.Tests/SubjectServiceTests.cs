using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

public class SubjectServiceTests
{
    [Fact]
    public void Add_ValidName_SavesSubjectAndReturnsId()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);

        // Act
        int subjectId = service.Add("Mathematik", "T. Muster");

        // Assert
        var saved = repository.GetById(subjectId);
        Assert.True(saved != null, "The subject was not saved");
        Assert.Equal("Mathematik", saved!.Name);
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
        Assert.Equal("Mathematik", saved.Name);
        Assert.Equal("T. Muster", saved.Teacher);
    }

    [Fact]
    public void Add_EmptyName_ThrowsValidationException()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add("   ", "T. Muster"));
        Assert.True(repository.GetAll().Count == 0, "A subject was saved despite the empty name");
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
    public void Delete_ExistingSubject_RemovesItFromRepository()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        var service = new SubjectService(repository);
        int subjectId = service.Add("Mathematik", "T. Muster");

        // Act
        service.Delete(subjectId);

        // Assert
        Assert.True(repository.GetById(subjectId) == null, "The subject still exists after deleting");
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
    public void GetAll_SubjectWithoutTeacher_ShowsPlaceholderText()
    {
        // Arrange
        var repository = new FakeSubjectRepository();
        repository.Add(new Subject { Name = "Mathematik", Teacher = "" });
        var service = new SubjectService(repository);

        // Act
        var subject = service.GetAll().Single();

        // Assert
        Assert.Equal(SubjectMapper.TextNoTeacher, subject.TeacherDisplay);
        Assert.Equal("1 Dokument", DisplayTexts.DocumentCount(1));
        Assert.Equal(string.Empty, subject.OpenDisplay);
    }
}
