namespace SchulApp.Dtos;

/// <summary>
/// What the UI needs from a document - including the subject name, so the UI does
/// not have to reach through the navigation property itself. Data only, no logic:
/// the DTO is filled by the DocumentMapper.
/// Deliberately not included: SubjectId (foreign key, not needed by the UI), the
/// full file path (only the file name is displayed) and the Subject object itself.
/// </summary>
public class DocumentDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;

    /// <summary>Name of the subject - only filled if the subject was loaded along with the document.</summary>
    public string SubjectName { get; set; } = string.Empty;

    /// <summary>File name without path, or a placeholder.</summary>
    public string FileDisplay { get; set; } = string.Empty;

    /// <summary>True if a file is linked - only then the file can be opened.</summary>
    public bool HasFile { get; set; }

    public bool HasDueDate { get; set; }

    /// <summary>Due date as "dd.MM.yyyy", or a placeholder.</summary>
    public string DueDateDisplay { get; set; } = string.Empty;

    /// <summary>Remaining time in plain text, e.g. "in 3 Tagen" or "2 Tage überfällig".</summary>
    public string RemainingText { get; set; } = string.Empty;

    public bool IsSubmitted { get; set; }
    public bool IsOverdue { get; set; }

    /// <summary>"✓" for submitted, "○" for open.</summary>
    public string StatusSymbol { get; set; } = string.Empty;

    /// <summary>"Abgegeben" or "Offen".</summary>
    public string StatusText { get; set; } = string.Empty;
}
