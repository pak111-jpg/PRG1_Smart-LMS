using System.Globalization;
using SchulApp.DataAccess;
using SchulApp.Models;

namespace SchulApp.Tests.Integration;

/// <summary>
/// The real DocumentRepository against an in-memory SQLite database: the LINQ
/// queries are translated to SQL and executed by SQLite - including its
/// peculiarities (LIKE and umlauts, wildcards, text comparison of dates).
/// </summary>
public class DocumentRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();
    private readonly SubjectRepository _subjects;
    private readonly DocumentRepository _documents;

    public DocumentRepositoryTests()
    {
        _subjects = new SubjectRepository(_database.ContextFactory);
        _documents = new DocumentRepository(_database.ContextFactory);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public void GetOpenDueDates_DocumentsOfSeveralSubjects_LoadsSubjectsInOneQuery()
    {
        // Arrange
        int germanId = AddSubject("Deutsch");
        int englishId = AddSubject("Englisch");
        int mathsId = AddSubject("Mathematik");
        AddDocument(mathsId, "Serie 3", DaysFromToday(3));
        AddDocument(germanId, "Aufsatz", DaysFromToday(1));
        AddDocument(englishId, "Vocabulary", DaysFromToday(2));
        AddDocument(englishId, "Abgegeben", DaysFromToday(1), isSubmitted: true);
        AddDocument(germanId, "Ohne Frist");
        _database.Queries.Reset();

        // Act
        var dueDates = _documents.GetOpenDueDates();

        // Assert
        Assert.Equal(new[] { "Aufsatz", "Vocabulary", "Serie 3" }, dueDates.Select(document => document.Title));
        Assert.Equal(new[] { "Deutsch", "Englisch", "Mathematik" }, dueDates.Select(document => document.Subject!.Name));
        Assert.Equal(1, _database.Queries.Count);
    }

    [Fact]
    public void GetBySubject_Documents_AreSortedAndLoadedWithoutSubject()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        int otherSubjectId = AddSubject("Deutsch");
        AddDocument(subjectId, "Ohne Frist");
        AddDocument(subjectId, "Abgegeben", DaysFromToday(1), isSubmitted: true);
        AddDocument(subjectId, "Später", DaysFromToday(5));
        AddDocument(subjectId, "Bald", DaysFromToday(1));
        AddDocument(otherSubjectId, "Anderes Fach", DaysFromToday(1));
        _database.Queries.Reset();

        // Act
        var documents = _documents.GetBySubject(subjectId);

        // Assert: open ones first, then by due date, without due date last, submitted at the end.
        Assert.Equal(new[] { "Bald", "Später", "Ohne Frist", "Abgegeben" }, documents.Select(document => document.Title));

        // No lazy loading: the subject stays empty and no further query is sent.
        Assert.All(documents, document => Assert.Null(document.Subject));
        Assert.Equal(1, _database.Queries.Count);
    }

    [Theory]
    [InlineData("PRÜF")]
    [InlineData("prüf")]
    [InlineData("Prüf")]
    public void Search_TitleWithUmlaut_IsFoundInAnyCase(string searchText)
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        AddDocument(subjectId, "Prüfung Kapitel 3");
        AddDocument(subjectId, "Serie 1");

        // Act
        var result = _documents.Search(searchText, DocumentFilter.All, DocumentSortOrder.Title);

        // Assert
        Assert.Equal("Prüfung Kapitel 3", Assert.Single(result).Title);
    }

    [Fact]
    public void Search_PercentSign_IsTakenLiterally()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        AddDocument(subjectId, "Rabatt 50%");
        AddDocument(subjectId, "Seite 500");

        // Act
        var result = _documents.Search("50%", DocumentFilter.All, DocumentSortOrder.Title);

        // Assert
        Assert.Equal("Rabatt 50%", Assert.Single(result).Title);
    }

    [Fact]
    public void Search_Underscore_IsTakenLiterally()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        AddDocument(subjectId, "notiz_1");
        AddDocument(subjectId, "notiz-1");

        // Act
        var result = _documents.Search("z_1", DocumentFilter.All, DocumentSortOrder.Title);

        // Assert
        Assert.Equal("notiz_1", Assert.Single(result).Title);
    }

    [Fact]
    public void Search_FilterOverdue_ReturnsOnlyOpenDocumentsWithPastDueDate()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        AddDocument(subjectId, "Überfällig", DaysFromToday(-1));
        AddDocument(subjectId, "Heute fällig", DaysFromToday(0));
        AddDocument(subjectId, "Abgegeben", DaysFromToday(-3), isSubmitted: true);
        AddDocument(subjectId, "Ohne Frist");

        // Act
        var result = _documents.Search(string.Empty, DocumentFilter.Overdue, DocumentSortOrder.DueDate);

        // Assert
        Assert.Equal("Überfällig", Assert.Single(result).Title);
    }

    [Fact]
    public void Search_FilterSubmitted_ReturnsOnlySubmittedDocuments()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        AddDocument(subjectId, "Offen");
        AddDocument(subjectId, "Abgegeben", isSubmitted: true);

        // Act
        var result = _documents.Search(string.Empty, DocumentFilter.Submitted, DocumentSortOrder.Title);

        // Assert
        Assert.Equal("Abgegeben", Assert.Single(result).Title);
    }

    [Fact]
    public void Search_SortBySubject_SortsBySubjectThenByTitle()
    {
        // Arrange
        int mathsId = AddSubject("Mathematik");
        int germanId = AddSubject("Deutsch");
        AddDocument(mathsId, "B-Serie");
        AddDocument(germanId, "Z-Aufsatz");
        AddDocument(mathsId, "A-Serie");

        // Act
        var result = _documents.Search(string.Empty, DocumentFilter.All, DocumentSortOrder.Subject);

        // Assert
        Assert.Equal(new[] { "Z-Aufsatz", "A-Serie", "B-Serie" }, result.Select(document => document.Title));
    }

    [Fact]
    public void Search_SortByDueDate_PutsDocumentsWithoutDueDateLast()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        AddDocument(subjectId, "Ohne Frist");
        AddDocument(subjectId, "Später", DaysFromToday(9));
        AddDocument(subjectId, "Früher", DaysFromToday(2));

        // Act
        var result = _documents.Search(string.Empty, DocumentFilter.All, DocumentSortOrder.DueDate);

        // Assert
        Assert.Equal(new[] { "Früher", "Später", "Ohne Frist" }, result.Select(document => document.Title));
    }

    [Fact]
    public void SetSubmitted_ExistingDocument_SavesStatusAndReturnsTrue()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        int documentId = AddDocument(subjectId, "Serie 1", DaysFromToday(1));

        // Act
        bool isFound = _documents.SetSubmitted(documentId, true);

        // Assert
        Assert.True(isFound, "The existing document was not found");
        Assert.True(_documents.GetById(documentId)!.IsSubmitted, "The status was not saved");
        Assert.Empty(_documents.GetOpenDueDates());
    }

    [Fact]
    public void SetSubmitted_UnknownId_ReturnsFalse()
    {
        // Act
        bool isFound = _documents.SetSubmitted(999, true);

        // Assert
        Assert.False(isFound, "A document that does not exist was reported as found");
    }

    [Fact]
    public void Add_BlankDueDateAndFilePath_AreStoredAsNull()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        var document = new Document
        {
            Title = "  Serie 1 ",
            Type = DocumentTypes.Assignment,
            FilePath = " ",
            DueDate = "",
            SubjectId = subjectId
        };

        // Act
        _documents.Add(document);

        // Assert
        var saved = _documents.GetById(document.Id);
        Assert.NotNull(saved);
        Assert.Equal("Serie 1", saved.Title);
        Assert.Null(saved.FilePath);
        Assert.Null(saved.DueDate);
    }

    [Fact]
    public void Update_ChangedTitleAndDueDate_AreSavedAndStatusIsKept()
    {
        // Arrange
        int subjectId = AddSubject("Mathematik");
        int documentId = AddDocument(subjectId, "Serie 1", DaysFromToday(1), isSubmitted: true);
        var document = _documents.GetById(documentId)!;
        document.Title = "Serie 1 (korrigiert)";
        document.DueDate = DaysFromToday(7);

        // Act
        _documents.Update(document);

        // Assert
        var saved = _documents.GetById(documentId)!;
        Assert.Equal("Serie 1 (korrigiert)", saved.Title);
        Assert.Equal(DaysFromToday(7), saved.DueDate);
        Assert.True(saved.IsSubmitted, "Updating must not change the submission status");
    }

    [Theory]
    [InlineData("50%", @"50\%")]
    [InlineData("z_1", @"z\_1")]
    [InlineData(@"a\b", @"a\\b")]
    [InlineData("normal", "normal")]
    public void EscapeLikePattern_SpecialCharacters_AreEscaped(string text, string expected)
    {
        // Act
        string escaped = DocumentRepository.EscapeLikePattern(text);

        // Assert
        Assert.Equal(expected, escaped);
    }

    private int AddSubject(string name)
    {
        var subject = new Subject { Name = name, Teacher = "T. Muster" };
        _subjects.Add(subject);
        return subject.Id;
    }

    private int AddDocument(int subjectId, string title, string? dueDate = null, bool isSubmitted = false)
    {
        var document = new Document
        {
            Title = title,
            Type = DocumentTypes.Assignment,
            DueDate = dueDate,
            IsSubmitted = isSubmitted,
            SubjectId = subjectId
        };
        _documents.Add(document);
        return document.Id;
    }

    /// <summary>A due date relative to today in the storage format, e.g. -1 = yesterday.</summary>
    private static string DaysFromToday(int days)
    {
        return DateTime.Today.AddDays(days).ToString(Document.DueDateFormat, CultureInfo.InvariantCulture);
    }
}
