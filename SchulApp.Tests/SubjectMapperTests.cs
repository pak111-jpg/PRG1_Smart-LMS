using SchulApp.Services;

namespace SchulApp.Tests;

public class SubjectMapperTests
{
    [Fact]
    public void GetInitials_TwoWords_TakesFirstLetterOfEach()
    {
        // Act
        string initials = SubjectMapper.GetInitials("prg eins");

        // Assert
        Assert.Equal("PE", initials);
    }

    [Fact]
    public void GetInitials_OneWord_TakesFirstTwoLetters()
    {
        // Act
        string initials = SubjectMapper.GetInitials("Mathe");

        // Assert
        Assert.Equal("MA", initials);
    }

    [Fact]
    public void GetInitials_SingleLetter_ReturnsItInUpperCase()
    {
        // Act
        string initials = SubjectMapper.GetInitials("m");

        // Assert
        Assert.Equal("M", initials);
    }

    [Fact]
    public void GetInitials_EmptyName_ReturnsPlaceholder()
    {
        // Act
        string initials = SubjectMapper.GetInitials("   ");

        // Assert
        Assert.Equal(SubjectMapper.InitialsWithoutName, initials);
    }
}
