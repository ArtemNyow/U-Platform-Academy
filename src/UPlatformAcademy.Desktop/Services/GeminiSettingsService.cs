using System.Text.RegularExpressions;

namespace UPlatformAcademy.Desktop.Services;

public sealed class GeminiSettingsService
{
    private const string DefaultModelName = "gemini-2.5-flash-lite";
    private static readonly Regex KeyPattern = new(@"^[A-Za-z0-9._-]{20,}$", RegexOptions.Compiled);

    public string? CurrentApiKey { get; private set; }
    public string ModelName { get; private set; } = DefaultModelName;

    public static bool IsValidKeyFormat(string? apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return false;

        return KeyPattern.IsMatch(apiKey.Trim());
    }

    public void SaveApiKey(string apiKey)
    {
        CurrentApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim();
    }

    public void ClearApiKey()
    {
        CurrentApiKey = null;
    }

    public void SaveModelName(string? modelName)
    {
        ModelName = string.IsNullOrWhiteSpace(modelName)
            ? DefaultModelName
            : modelName.Trim();
    }
}