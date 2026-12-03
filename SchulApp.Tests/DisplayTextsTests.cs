using SchulApp.Services;

namespace SchulApp.Tests;

/// <summary>Singular and plural of the document count - shown in three places of the app.</summary>
public class DisplayTextsTests
{
    [Theory]
    [InlineData(0, "0 Dokumente")]
    [InlineData(1, "1 Dokument")]
    [InlineData(2, "2 Dokumente")]
    public void DocumentCount_Count_UsesSingularOnlyForOne(int count, string expected)
    {
        // Act
        string text = DisplayTexts.DocumentCount(count);

        // Assert
        Assert.Equal(expected, text);
    }
}
