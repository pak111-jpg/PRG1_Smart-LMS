namespace SchulApp.Dtos;

/// <summary>
/// One row of the submission statistics: figures about the documents of one subject
/// (or of all subjects together). Data only - calculated by the StatisticsService.
/// </summary>
public class SubjectStatisticsDto
{
    public string SubjectName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Submitted { get; set; }
    public int Open { get; set; }
    public int Overdue { get; set; }

    /// <summary>Share of submitted documents in percent (0 to 100); 0 without documents.</summary>
    public int SubmittedPercent { get; set; }

    /// <summary>E.g. "40 %" - or a placeholder if there are no documents.</summary>
    public string PercentDisplay { get; set; } = string.Empty;
}
