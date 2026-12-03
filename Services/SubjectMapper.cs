using SchulApp.Dtos;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Maps a Subject including its documents to a SubjectDto and creates the display
/// texts along the way. A separate class so the SubjectService only contains
/// rules and workflows (single responsibility).
/// </summary>
public static class SubjectMapper
{
    public const string TextNoTeacher = "Keine Lehrperson";
    public const string InitialsWithoutName = "?";

    private const int InitialsLength = 2;

    /// <summary>
    /// The two figures are calculated from the navigation property - the subject
    /// must therefore be loaded together with its documents.
    /// </summary>
    public static SubjectDto ToDto(Subject subject)
    {
        int documentCount = subject.Documents.Count;
        int openCount = subject.Documents.Count(document => !document.IsSubmitted);

        return new SubjectDto
        {
            Id = subject.Id,
            Name = subject.Name,
            Teacher = subject.Teacher,
            Initials = GetInitials(subject.Name),
            TeacherDisplay = string.IsNullOrWhiteSpace(subject.Teacher) ? TextNoTeacher : subject.Teacher,
            DocumentCount = documentCount,
            OpenCount = openCount,
            DocumentsDisplay = DisplayTexts.DocumentCount(documentCount),
            OpenDisplay = openCount == 0 ? string.Empty : $" · {openCount} offen"
        };
    }

    /// <summary>
    /// Initials for the round avatar. With several words, the first letter of each
    /// of the first two words ("PRG I" gives "PI"); with one word, its first two
    /// letters ("Mathe" gives "MA").
    /// </summary>
    public static string GetInitials(string name)
    {
        string trimmed = name.Trim();
        if (trimmed.Length == 0) return InitialsWithoutName;

        string[] words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length >= InitialsLength)
            return $"{char.ToUpper(words[0][0])}{char.ToUpper(words[1][0])}";

        return trimmed.Length >= InitialsLength
            ? trimmed.Substring(0, InitialsLength).ToUpperInvariant()
            : trimmed.ToUpperInvariant();
    }
}
