using SchulApp.Models;
using SchulApp.Services;
using SchulApp.Tests.Fakes;

namespace SchulApp.Tests;

public class StatisticsServiceTests
{
    [Fact]
    public void GetStatisticsPerSubject_SubjectWithMixedDocuments_CalculatesFigures()
    {
        // Arrange
        var yesterday = DateTime.Today.AddDays(-1).ToString(Document.DueDateFormat);
        var subjectRepository = new FakeSubjectRepository();
        subjectRepository.Add(new Subject
        {
            Name = "Mathematik",
            Documents =
            {
                new Document { Title = "Abgegeben", IsSubmitted = true },
                new Document { Title = "Offen", IsSubmitted = false },
                new Document { Title = "Überfällig", IsSubmitted = false, DueDate = yesterday }
            }
        });
        var service = new StatisticsService(subjectRepository, new FakeDocumentRepository());

        // Act
        var statistics = service.GetStatisticsPerSubject().Single();

        // Assert
        Assert.Equal("Mathematik", statistics.SubjectName);
        Assert.Equal(3, statistics.Total);
        Assert.Equal(1, statistics.Submitted);
        Assert.Equal(2, statistics.Open);
        Assert.Equal(1, statistics.Overdue);
        Assert.Equal(33, statistics.SubmittedPercent);
        Assert.Equal("33 %", statistics.PercentDisplay);
    }

    [Fact]
    public void GetStatisticsPerSubject_SubjectWithoutDocuments_ShowsZeroAndPlaceholder()
    {
        // Arrange
        var subjectRepository = new FakeSubjectRepository();
        subjectRepository.Add(new Subject { Name = "Mathematik" });
        var service = new StatisticsService(subjectRepository, new FakeDocumentRepository());

        // Act
        var statistics = service.GetStatisticsPerSubject().Single();

        // Assert
        Assert.Equal(0, statistics.Total);
        Assert.Equal(0, statistics.SubmittedPercent);
        Assert.Equal(DisplayTexts.NoValue, statistics.PercentDisplay);
    }

    [Fact]
    public void GetOverallStatistics_DocumentsFromSeveralSubjects_SumsAcrossAllSubjects()
    {
        // Arrange
        var documentRepository = new FakeDocumentRepository();
        documentRepository.Add(new Document { Title = "A", SubjectId = 1, IsSubmitted = true });
        documentRepository.Add(new Document { Title = "B", SubjectId = 1, IsSubmitted = true });
        documentRepository.Add(new Document { Title = "C", SubjectId = 2, IsSubmitted = true });
        documentRepository.Add(new Document { Title = "D", SubjectId = 2, IsSubmitted = false });
        var service = new StatisticsService(new FakeSubjectRepository(), documentRepository);

        // Act
        var overall = service.GetOverallStatistics();

        // Assert
        Assert.Equal(StatisticsService.OverallLabel, overall.SubjectName);
        Assert.Equal(4, overall.Total);
        Assert.Equal(3, overall.Submitted);
        Assert.Equal(75, overall.SubmittedPercent);
    }
}
