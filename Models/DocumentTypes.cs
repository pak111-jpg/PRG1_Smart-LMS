namespace SchulApp.Models;

/// <summary>
/// The document types offered in the input form. Defined in one place so the
/// labels are not scattered through the code as loose strings. The values are
/// German because they are shown to the user and stored in the database.
/// </summary>
public static class DocumentTypes
{
    public const string Assignment = "Auftrag";
    public const string Exam = "Prüfung";
    public const string Notes = "Notizen";
    public const string Script = "Skript";
    public const string Project = "Projekt";

    /// <summary>Used when no type is given while filing a document.</summary>
    public const string Default = Assignment;

    /// <summary>All types in the order of the selection list.</summary>
    public static IReadOnlyList<string> All { get; } = new[] { Assignment, Exam, Notes, Script, Project };
}
