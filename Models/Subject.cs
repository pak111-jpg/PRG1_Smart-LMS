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
    public string Name { get; set; } = string.Empty;
    public string Teacher { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;

    /// <summary>Navigation property of the 1:N relationship. Only filled when loaded with Include().</summary>
    public ICollection<Document> Documents { get; set; } = new List<Document>();
}
