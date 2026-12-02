namespace SchulApp.Dtos;

/// <summary>
/// What the UI needs from a subject: master data, ready-made display texts and two
/// figures calculated from the subject's documents during mapping.
/// Data only, no logic - the DTO is filled by the SubjectMapper.
/// Deliberately not included: CreatedAt (never displayed) and the list of documents
/// (the UI loads documents separately through the DocumentService).
/// </summary>
public class SubjectDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Teacher { get; set; } = string.Empty;

    /// <summary>Initials for the round avatar in the subject list, e.g. "PR".</summary>
    public string Initials { get; set; } = string.Empty;

    /// <summary>The teacher or a placeholder text if none is set.</summary>
    public string TeacherDisplay { get; set; } = string.Empty;

    public int DocumentCount { get; set; }
    public int OpenCount { get; set; }

    /// <summary>E.g. "1 Dokument" or "3 Dokumente".</summary>
    public string DocumentsDisplay { get; set; } = string.Empty;

    /// <summary>Addition for the subject list, e.g. " · 2 offen" - empty if nothing is open.</summary>
    public string OpenDisplay { get; set; } = string.Empty;
}
