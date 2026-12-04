using SchulApp.DataAccess;
using SchulApp.Services;

namespace SchulApp.Tests;

/// <summary>
/// Tests for the rules of the SubjectService that are decided before anything is
/// saved or loaded. None of these tests reaches the database: the service rejects
/// the name before it calls the repository.
/// </summary>
public class SubjectServiceTests
{
    [Fact]
    public void Add_EmptyName_ThrowsValidationException()
    {
        // Arrange
        var service = new SubjectService(new SubjectRepository(), new DocumentRepository());

        // Act + Assert
        var exception = Assert.Throws<ValidationException>(() => service.Add("   ", "T. Muster"));
        Assert.Equal(SubjectService.MessageNameMissing, exception.Message);
    }

    [Fact]
    public void Add_NameTooLong_ThrowsValidationException()
    {
        // Arrange
        var service = new SubjectService(new SubjectRepository(), new DocumentRepository());
        string tooLongName = new('A', SubjectService.MaxNameLength + 1);

        // Act + Assert
        Assert.Throws<ValidationException>(() => service.Add(tooLongName, string.Empty));
    }
}
