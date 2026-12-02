namespace SchulApp.Services;

/// <summary>
/// Text snippets that must read the same in several places of the app.
/// The texts are German because they are shown to the user.
/// </summary>
public static class DisplayTexts
{
    /// <summary>Placeholder for "no value", e.g. for a document without a due date.</summary>
    public const string NoValue = "–";

    /// <summary>Count with correct singular/plural: "1 Dokument", "3 Dokumente".</summary>
    public static string DocumentCount(int count)
    {
        return count == 1 ? "1 Dokument" : $"{count} Dokumente";
    }
}
