using SchulApp.DataAccess;
using SchulApp.Dtos;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Statistics on the submission status: calculates per subject and across all
/// subjects how many documents are submitted, open and overdue. Read-only - and
/// knows only the interfaces ISubjectRepository and IDocumentRepository from the
/// data access layer.
/// </summary>
public class StatisticsService
{
    /// <summary>Label of the total row; German because it is shown to the user.</summary>
    public const string OverallLabel = "Alle Fächer";

    private const double OneHundredPercent = 100.0;

    private readonly ISubjectRepository _subjectRepository;
    private readonly IDocumentRepository _documentRepository;

    public StatisticsService(ISubjectRepository subjectRepository, IDocumentRepository documentRepository)
    {
        _subjectRepository = subjectRepository;
        _documentRepository = documentRepository;
    }

    /// <summary>
    /// One row per subject, alphabetically. Subjects without documents appear
    /// with 0 so the statistics show all subjects.
    /// </summary>
    public List<SubjectStatisticsDto> GetStatisticsPerSubject()
    {
        return _subjectRepository.GetAllWithDocuments()
            .Select(subject => Calculate(subject.Name, subject.Documents))
            .ToList();
    }

    /// <summary>Total across all subjects - the footer of the statistics.</summary>
    public SubjectStatisticsDto GetOverallStatistics()
    {
        return Calculate(OverallLabel, _documentRepository.GetAll());
    }

    private static SubjectStatisticsDto Calculate(string label, IEnumerable<Document> documents)
    {
        var list = documents.ToList();
        DateTime today = DateTime.Today;

        int total = list.Count;
        int submitted = list.Count(document => document.IsSubmitted);
        int submittedPercent = total == 0 ? 0 : (int)Math.Round(OneHundredPercent * submitted / total);

        return new SubjectStatisticsDto
        {
            SubjectName = label,
            Total = total,
            Submitted = submitted,
            Open = total - submitted,
            Overdue = list.Count(document => document.IsOverdueOn(today)),
            SubmittedPercent = submittedPercent,
            PercentDisplay = total == 0 ? DisplayTexts.NoValue : $"{submittedPercent} %"
        };
    }
}
