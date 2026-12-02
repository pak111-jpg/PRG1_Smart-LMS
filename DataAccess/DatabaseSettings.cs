using System.IO;
using System.Text.Json;

namespace SchulApp.DataAccess;

/// <summary>
/// Provides the connection string to the database. It can be overridden in a local
/// appsettings.json next to the app; that file is not versioned (see .gitignore),
/// appsettings.Example.json serves as the template.
/// Without the file, the local SQLite file is used.
/// </summary>
public static class DatabaseSettings
{
    public const string DefaultConnectionString = "Data Source=schulapp.db";
    public const string FileName = "appsettings.json";

    private const string ConnectionStringsSection = "ConnectionStrings";
    private const string ConnectionName = "SchulApp";

    private static string? s_connectionString;

    /// <summary>The effective connection string; determined on first access.</summary>
    /// <exception cref="InvalidOperationException">If appsettings.json does not contain valid JSON.</exception>
    public static string ConnectionString => s_connectionString ??= Resolve();

    /// <summary>
    /// Reads the connection string from the content of a settings file.
    /// </summary>
    /// <returns>The value of ConnectionStrings:SchulApp - or null if it is missing or empty.</returns>
    /// <exception cref="JsonException">If the content is not valid JSON.</exception>
    public static string? ReadFromJson(string json)
    {
        using var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
        if (!document.RootElement.TryGetProperty(ConnectionStringsSection, out var section)) return null;
        if (section.ValueKind != JsonValueKind.Object) return null;
        if (!section.TryGetProperty(ConnectionName, out var value)) return null;
        if (value.ValueKind != JsonValueKind.String) return null;

        string? connectionString = value.GetString();
        return string.IsNullOrWhiteSpace(connectionString) ? null : connectionString;
    }

    private static string Resolve()
    {
        string path = Path.Combine(AppContext.BaseDirectory, FileName);
        if (!File.Exists(path)) return DefaultConnectionString;

        try
        {
            return ReadFromJson(File.ReadAllText(path)) ?? DefaultConnectionString;
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"Die Datei {FileName} enthält kein gültiges JSON: {exception.Message}", exception);
        }
    }
}
