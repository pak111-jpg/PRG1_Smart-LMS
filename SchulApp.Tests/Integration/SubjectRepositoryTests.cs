using SchulApp.DataAccess;
using SchulApp.Models;

namespace SchulApp.Tests.Integration;

/// <summary>The real SubjectRepository against an in-memory SQLite database.</summary>
public class SubjectRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();
    private readonly SubjectRepository _subjects;
    private readonly DocumentRepository _documents;

    public SubjectRepositoryTests()
    {
        _subjects = new SubjectRepository(_database.ContextFactory);
        _documents = new DocumentRepository(_database.ContextFactory);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public void GetAll_NamesInMixedCase_SortsAlphabeticallyIgnoringCase()
    {
        // Arrange
        AddSubject("beta");
        AddSubject("Gamma");
        AddSubject("Alpha");

        // Act
        var names = _subjects.GetAll().Select(subject => subject.Name).ToList();

        // Assert
        Assert.Equal(new[] { "Alpha", "beta", "Gamma" }, names);
    }

    [Fact]
    public void GetAllWithDocuments_SeveralSubjects_LoadsEverythingInOneQuery()
    {
        // Arrange
        foreach (var name in new[] { "Deutsch", "Englisch", "Mathematik" })
        {
            int subjectId = AddSubject(name);
            AddDocument(subjectId, $"{name} Serie 1");
            AddDocument(subjectId, $"{name} Serie 2");
        }
        _database.Queries.Reset();

        // Act
        var subjects = _subjects.GetAllWithDocuments();

        // Assert
        Assert.Equal(3, subjects.Count);
        Assert.All(subjects, subject => Assert.Equal(2, subject.Documents.Count));
        Assert.Equal(1, _database.Queries.Count);
    }

    [Fact]
    public void NameExists_SameNameWithUmlautInOtherCase_ReturnsTrue()
    {
        // Arrange: SQLite NOCASE alone would treat "Ö" and "ö" as different.
        AddSubject("Französisch");

        // Act
        bool exists = _subjects.NameExists("FRANZÖSISCH");

        // Assert
        Assert.True(exists, "Upper and lower case of umlauts must not create a second subject");
    }

    [Fact]
    public void NameExists_OnlyTheSubjectItself_ReturnsFalse()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");

        // Act
        bool exists = _subjects.NameExists("mathematik", exceptId: subjectId);

        // Assert
        Assert.False(exists, "When renaming, the subject itself must not count as a duplicate");
    }

    [Fact]
    public void Add_WithoutCreatedAt_SetsTimestampAndTrimsTexts()
    {
        // Arrange
        var subject = new Subject { Name = "  Mathematik ", Teacher = " T. Muster " };

        // Act
        _subjects.Add(subject);

        // Assert
        var saved = _subjects.GetById(subject.Id);
        Assert.NotNull(saved);
        Assert.Equal("Mathematik", saved.Name);
        Assert.Equal("T. Muster", saved.Teacher);
        Assert.False(string.IsNullOrWhiteSpace(saved.CreatedAt), "The creation timestamp is missing");
    }

    [Fact]
    public void Update_ChangedValues_AreSavedAndCreatedAtIsKept()
    {
        // Arrange
        int subjectId = AddSubject("Mathe");
        var subject = _subjects.GetById(subjectId)!;
        string createdAt = subject.CreatedAt;
        subject.Name = "Mathematik ";
        subject.Teacher = "A. Andere";

        // Act
        _subjects.Update(subject);

        // Assert
        var saved = _subjects.GetById(subjectId)!;
        Assert.Equal("Mathematik", saved.Name);
        Assert.Equal("A. Andere", saved.Teacher);
        Assert.Equal(createdAt, saved.CreatedAt);
    }

    [Fact]
    public void Delete_SubjectWithDocuments_DeletesDocumentsByCascade()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        int otherSubjectId = AddSubject("Deutsch");
        AddDocument(subjectId, "Serie 1");
        AddDocument(subjectId, "Serie 2");
        AddDocument(otherSubjectId, "Aufsatz");

        // Act
        _subjects.Delete(subjectId);

        // Assert
        Assert.Null(_subjects.GetById(subjectId));
        var remaining = Assert.Single(_documents.GetAll());
        Assert.Equal("Aufsatz", remaining.Title);
    }

    private int AddSubject(string name)
    {
        var subject = new Subject { Name = name, Teacher = "T. Muster" };
        _subjects.Add(subject);
        return subject.Id;
    }

    private void AddDocument(int subjectId, string title)
    {
        _documents.Add(new Document { Title = title, Type = DocumentTypes.Assignment, SubjectId = subjectId });
    }
}
