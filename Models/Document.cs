using System.Globalization;

namespace SchulApp.Models;

/// <summary>
/// Entity 2 (the N side). Texts for display live in DocumentDto, not here.
/// </summary>
public class Document
{
    /// <summary>
    /// Storage format of the due date. Stored as text in this format, the database
    /// sorts it the same way as a real date.
    /// </summary>
    public const string DueDateFormat = "yyyy-MM-dd";

    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? DueDate { get; set; }
    public bool IsSubmitted { get; set; }
    public int SubjectId { get; set; }

    /// <summary>Navigation property to the 1 side. Only filled where the repository assigns it (due date list and search).</summary>
    public Subject? Subject { get; set; }

    /// <summary>The due date as a date - null if no (valid) due date is set.</summary>
    public DateTime? DueDateAsDate =>
        DateTime.TryParse(DueDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.Date
            : null;

    public bool HasDueDate => DueDateAsDate.HasValue;

    /// <summary>
    /// Overdue means: still open and the due date is before the reference date.
    /// The reference date is passed in so the rule can be tested without the system clock.
    /// </summary>
    public bool IsOverdueOn(DateTime referenceDate)
    {
        return !IsSubmitted && DueDateAsDate.HasValue && DueDateAsDate.Value < referenceDate.Date;
    }
}
