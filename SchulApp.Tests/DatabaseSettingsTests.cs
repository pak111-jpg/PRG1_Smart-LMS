using System.Text.Json;
using SchulApp.DataAccess;

namespace SchulApp.Tests;

public class DatabaseSettingsTests
{
    [Fact]
    public void ReadFromJson_WithConnectionString_ReturnsValue()
    {
        // Arrange
        string json = """{ "ConnectionStrings": { "SchulApp": "Data Source=test.db" } }""";

        // Act
        string? connectionString = DatabaseSettings.ReadFromJson(json);

        // Assert
        Assert.Equal("Data Source=test.db", connectionString);
    }

    [Fact]
    public void ReadFromJson_WithoutEntry_ReturnsNull()
    {
        // Arrange
        string json = """{ "ConnectionStrings": { } }""";

        // Act
        string? connectionString = DatabaseSettings.ReadFromJson(json);

        // Assert
        Assert.True(connectionString == null, "Without an entry the default must apply");
    }

    [Fact]
    public void ReadFromJson_EmptyValue_ReturnsNull()
    {
        // Arrange
        string json = """{ "ConnectionStrings": { "SchulApp": "  " } }""";

        // Act
        string? connectionString = DatabaseSettings.ReadFromJson(json);

        // Assert
        Assert.True(connectionString == null, "An empty value must not override the default");
    }

    [Fact]
    public void ReadFromJson_InvalidJson_ThrowsJsonException()
    {
        // Arrange
        string json = "{ this is not JSON";

        // Act + Assert
        Assert.ThrowsAny<JsonException>(() => DatabaseSettings.ReadFromJson(json));
    }
}
