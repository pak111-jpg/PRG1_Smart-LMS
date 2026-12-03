using SchulApp.Models;
using SchulApp.Services;

namespace SchulApp.Tests;

/// <summary>
/// GetRemainingText has six cases - one test per case. In addition the cases of
/// the "overdue" rule.
/// </summary>
public class DocumentMapperTests
{
    private static readonly DateTime s_today = new(2026, 11, 13);

    [Fact]
    public void GetRemainingText_WithoutDueDate_ReturnsEmptyText()
    {
        // Act
        string remainingText = DocumentMapper.GetRemainingText(null, s_today);

        // Assert
        Assert.Equal(string.Empty, remainingText);
    }

    [Fact]
    public void GetRemainingText_DueDateSeveralDaysAgo_StatesNumberOfDaysOverdue()
    {
        // Act
        string remainingText = DocumentMapper.GetRemainingText(s_today.AddDays(-5), s_today);

        // Assert
        Assert.Equal("5 Tage überfällig", remainingText);
    }

    [Fact]
    public void GetRemainingText_DueDateYesterday_UsesSingular()
    {
        // Act
        string remainingText = DocumentMapper.GetRemainingText(s_today.AddDays(-1), s_today);

        // Assert
        Assert.Equal("1 Tag überfällig", remainingText);
    }

    [Fact]
    public void GetRemainingText_DueDateToday_ReturnsDueToday()
    {
        // Act
        string remainingText = DocumentMapper.GetRemainingText(s_today, s_today);

        // Assert
        Assert.Equal("heute fällig", remainingText);
    }

    [Fact]
    public void GetRemainingText_DueDateTomorrow_ReturnsDueTomorrow()
    {
        // Act
        string remainingText = DocumentMapper.GetRemainingText(s_today.AddDays(1), s_today);

        // Assert
        Assert.Equal("morgen fällig", remainingText);
    }

    [Fact]
    public void GetRemainingText_DueDateInSeveralDays_StatesNumberOfDays()
    {
        // Act
        string remainingText = DocumentMapper.GetRemainingText(s_today.AddDays(3), s_today);

        // Assert
        Assert.Equal("in 3 Tagen", remainingText);
    }

    [Fact]
    public void IsOverdueOn_OpenAndDueDateBeforeReferenceDate_ReturnsTrue()
    {
        // Arrange
        var document = new Document { DueDate = "2026-11-12", IsSubmitted = false };

        // Act
        bool isOverdue = document.IsOverdueOn(s_today);

        // Assert
        Assert.True(isOverdue, "An open document due yesterday is not considered overdue");
    }

    [Fact]
    public void IsOverdueOn_DueDateOnReferenceDate_ReturnsFalse()
    {
        // Arrange
        var document = new Document { DueDate = "2026-11-13", IsSubmitted = false };

        // Act
        bool isOverdue = document.IsOverdueOn(s_today);

        // Assert
        Assert.False(isOverdue, "On the due date itself a document is not yet overdue");
    }

    [Fact]
    public void IsOverdueOn_SubmittedDespitePastDueDate_ReturnsFalse()
    {
        // Arrange
        var document = new Document { DueDate = "2026-11-01", IsSubmitted = true };

        // Act
        bool isOverdue = document.IsOverdueOn(s_today);

        // Assert
        Assert.False(isOverdue, "A submitted document cannot be overdue");
    }

    [Fact]
    public void IsOverdueOn_WithoutDueDate_ReturnsFalse()
    {
        // Arrange
        var document = new Document { DueDate = null, IsSubmitted = false };

        // Act
        bool isOverdue = document.IsOverdueOn(s_today);

        // Assert
        Assert.False(isOverdue, "Without a due date a document cannot be overdue");
    }

    [Fact]
    public void ToDto_DocumentWithSubjectAndFile_FillsDisplayFields()
    {
        // Arrange
        var document = new Document
        {
            Id = 7,
            Title = "Projektdokumentation",
            Type = DocumentTypes.Exam,
            FilePath = @"C:\Schule\PRG\doku.docx",
            DueDate = "2026-11-17",
            IsSubmitted = false,
            Subject = new Subject { Name = "PRG I" }
        };

        // Act
        var dto = DocumentMapper.ToDto(document, s_today);

        // Assert
        Assert.Equal(7, dto.Id);
        Assert.Equal("PRG I", dto.SubjectName);
        Assert.Equal("doku.docx", dto.FileDisplay);
        Assert.True(dto.HasFile, "A document with a file path must be marked as having a file");
        Assert.Equal("17.11.2026", dto.DueDateDisplay);
        Assert.Equal("in 4 Tagen", dto.RemainingText);
        Assert.Equal(DocumentMapper.TextOpen, dto.StatusText);
        Assert.Equal(DocumentMapper.SymbolOpen, dto.StatusSymbol);
        Assert.True(dto.HasDueDate, "The due date that was set was not recognised");
    }

    [Fact]
    public void ToEditDto_Document_ReturnsRawValuesInsteadOfDisplayTexts()
    {
        // Arrange
        var document = new Document
        {
            Id = 7,
            Title = "Projektdokumentation",
            Type = DocumentTypes.Exam,
            FilePath = @"C:\Schule\PRG\doku.docx",
            DueDate = "2026-11-17"
        };

        // Act
        var dto = DocumentMapper.ToEditDto(document);

        // Assert
        Assert.Equal(7, dto.Id);
        Assert.Equal("Projektdokumentation", dto.Title);
        Assert.Equal(DocumentTypes.Exam, dto.Type);
        Assert.Equal(@"C:\Schule\PRG\doku.docx", dto.FilePath);
        Assert.Equal(new DateTime(2026, 11, 17), dto.DueDate);
    }

    [Fact]
    public void ToEditDto_InvalidStoredDueDate_ReturnsNoDueDate()
    {
        // Arrange
        var document = new Document { Title = "Alt", DueDate = "kein Datum" };

        // Act
        var dto = DocumentMapper.ToEditDto(document);

        // Assert
        Assert.Null(dto.DueDate);
    }

    [Fact]
    public void ToDto_DocumentWithoutDueDateAndFile_UsesPlaceholders()
    {
        // Arrange
        var document = new Document { Title = "Notizen", IsSubmitted = true };

        // Act
        var dto = DocumentMapper.ToDto(document, s_today);

        // Assert
        Assert.Equal(DisplayTexts.NoValue, dto.FileDisplay);
        Assert.Equal(DisplayTexts.NoValue, dto.DueDateDisplay);
        Assert.Equal(string.Empty, dto.SubjectName);
        Assert.Equal(DocumentMapper.TextSubmitted, dto.StatusText);
        Assert.False(dto.HasDueDate, "Without a due date HasDueDate must not be set");
    }
}
