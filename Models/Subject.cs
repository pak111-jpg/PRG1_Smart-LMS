namespace SchulApp.Models;

/// <summary>
/// Entity 1 of the 1:N relationship. Contains only what is stored in the Subject
/// table plus the navigation property. Everything for display lives in SubjectDto.
/// </summary>
public class Subject
{
    /// <summary>Storage format of the creation timestamp.</summary>
    public const string CreatedAtFormat = "yyyy-MM-dd HH:mm:ss";

    public int Id { get; set; }

    /// <summary>Always stored in the spelling of <see cref="NormalizeName"/>, so every subject exists only once.</summary>
    public string Name { get; set; } = string.Empty;
    public string Teacher { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;

    /// <summary>Navigation property of the 1:N relationship. Only filled where the service assigns the documents (subject list).</summary>
    public ICollection<Document> Documents { get; set; } = new List<Document>();

    /// <summary>
    /// The one spelling of a subject name: without surrounding spaces and in upper
    /// case. "Mathe", "mathe" and " MATHE " all become "MATHE" - that makes the
    /// uniqueness check a simple equality comparison in the database.
    /// </summary>
    public static string NormalizeName(string? name)
    {
        return (name ?? string.Empty).Trim().ToUpperInvariant();
    }
}
