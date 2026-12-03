using SchulApp.DataAccess;
using SchulApp.Models;

namespace SchulApp.Services;

/// <summary>
/// Workflow at program start: prepare the database and create sample data on the
/// very first start. The UI only calls Initialize(). Like the other services it only
/// knows interfaces from the data access layer.
/// </summary>
public class StartupService
{
    private readonly IDbInitializer _dbInitializer;
    private readonly ISubjectRepository _subjectRepository;
    private readonly IDocumentRepository _documentRepository;

    public StartupService(IDbInitializer dbInitializer, ISubjectRepository subjectRepository,
        IDocumentRepository documentRepository)
    {
        _dbInitializer = dbInitializer;
        _subjectRepository = subjectRepository;
        _documentRepository = documentRepository;
    }

    public void Initialize()
    {
        _dbInitializer.Initialize();
        CreateSampleData();
    }

    /// <summary>
    /// Creates sample data as long as there is no subject yet - so the interface
    /// is not empty on the very first start.
    /// </summary>
    public void CreateSampleData()
    {
        if (_subjectRepository.GetAll().Count > 0) return;

        DateTime today = DateTime.Today;

        int programmingId = CreateSubject("PRG I", "M. Keller");
        int securityId = CreateSubject("ISM", "S. Brunner");
        int dataStructuresId = CreateSubject("LDS II", "A. Marti");

        CreateDocument("Übung 4 – Schleifen", DocumentTypes.Assignment, today.AddDays(-2), programmingId);
        CreateDocument("Projektdokumentation", DocumentTypes.Project, today.AddDays(4), programmingId);
        CreateDocument("Zusammenfassung Kapitel 1–3", DocumentTypes.Notes, null, programmingId);
        CreateDocument("Fallstudie Datenschutz", DocumentTypes.Assignment, today.AddDays(1), securityId);
        CreateDocument("Vorbereitung Prüfung", DocumentTypes.Exam, today.AddDays(11), dataStructuresId);
    }

    private int CreateSubject(string name, string teacher)
    {
        var subject = new Subject { Name = name, Teacher = teacher };
        _subjectRepository.Add(subject);
        return subject.Id;
    }

    private void CreateDocument(string title, string type, DateTime? dueDate, int subjectId)
    {
        _documentRepository.Add(new Document
        {
            Title = title,
            Type = type,
            DueDate = dueDate?.ToString(Document.DueDateFormat),
            SubjectId = subjectId
        });
    }
}
