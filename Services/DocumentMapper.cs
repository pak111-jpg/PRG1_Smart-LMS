using SchulApp.Dtos;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Maps a Document to a DocumentDto and creates all display texts along the way.
/// A separate class so the DocumentService only contains rules and workflows
/// (single responsibility). The reference date "today" is passed in - that makes
/// the mapping testable without the system clock.
/// </summary>
public static class DocumentMapper
{
    public const string DueDateDisplayFormat = "dd.MM.yyyy";
    public const string SymbolSubmitted = "✓";
    public const string SymbolOpen = "○";
    public const string TextSubmitted = "Abgegeben";
    public const string TextOpen = "Offen";

    public static DocumentDto ToDto(Document document, DateTime today)
    {
        return new DocumentDto
        {
            Id = document.Id,
            Title = document.Title,
            Type = document.Type,
            SubjectName = document.Subject?.Name ?? string.Empty,
            FileDisplay = GetFileDisplay(document.FilePath),
            HasFile = !string.IsNullOrWhiteSpace(document.FilePath),
            HasDueDate = document.HasDueDate,
            DueDateDisplay = document.DueDateAsDate?.ToString(DueDateDisplayFormat) ?? DisplayTexts.NoValue,
            RemainingText = GetRemainingText(document.DueDateAsDate, today),
            IsSubmitted = document.IsSubmitted,
            IsOverdue = document.IsOverdueOn(today),
            StatusSymbol = document.IsSubmitted ? SymbolSubmitted : SymbolOpen,
            StatusText = document.IsSubmitted ? TextSubmitted : TextOpen
        };
    }

    /// <summary>The raw, editable values for the edit dialog - no display texts.</summary>
    public static DocumentEditDto ToEditDto(Document document)
    {
        return new DocumentEditDto
        {
            Id = document.Id,
            Title = document.Title,
            Type = document.Type,
            FilePath = document.FilePath,
            DueDate = document.DueDateAsDate
        };
    }

    /// <summary>
    /// Remaining time until the due date in plain text, e.g. "in 3 Tagen" or
    /// "2 Tage überfällig". An empty text without a due date.
    /// </summary>
    public static string GetRemainingText(DateTime? dueDate, DateTime today)
    {
        if (!dueDate.HasValue) return string.Empty;

        int daysUntilDue = (dueDate.Value.Date - today.Date).Days;
        return daysUntilDue switch
        {
            < -1 => $"{-daysUntilDue} Tage überfällig",
            -1 => "1 Tag überfällig",
            0 => "heute fällig",
            1 => "morgen fällig",
            _ => $"in {daysUntilDue} Tagen"
        };
    }

    /// <summary>File name without path - or the placeholder if no file is linked.</summary>
    private static string GetFileDisplay(string? filePath)
    {
        return string.IsNullOrWhiteSpace(filePath)
            ? DisplayTexts.NoValue
            : System.IO.Path.GetFileName(filePath);
    }
}
