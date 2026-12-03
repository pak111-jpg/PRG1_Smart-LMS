namespace SchulApp.Dtos;

/// <summary>
/// The editable values of a document - used in both directions: the service fills
/// it for the edit dialog, the dialog sends it back with the changes.
/// Unlike <see cref="DocumentDto"/> it contains raw values instead of display texts:
/// the full file path and the due date as a date, so the dialog can show them in
/// its input fields. Status and subject are deliberately not included - they are
/// not changed in the dialog.
/// </summary>
public class DocumentEditDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public DateTime? DueDate { get; set; }
}
