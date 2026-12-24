using System.Text.Json;

namespace CvJobMatcher.Api.Matching;

/// <summary>The model's answer did not have the shape we asked for.</summary>
public sealed class InvalidModelOutputException(string reason, Exception? inner = null) : Exception(reason, inner);

/// <summary>
/// Turns the model's JSON into a <see cref="MatchResult"/>. Structured outputs make a broken
/// answer rare, but the app must never show half a result, so every field is checked here and
/// anything off throws <see cref="InvalidModelOutputException"/> (the analyzer then retries once).
/// </summary>
public static class MatchResultParser
{
    private const int MaxSummaryChars = 1_000;
    private const int MaxItemChars = 300;

    public static MatchResult Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) throw new InvalidModelOutputException("The answer was empty.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InvalidModelOutputException("The answer was not valid JSON.", ex);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new InvalidModelOutputException("The answer was not a JSON object.");

            return new MatchResult
            {
                Score = ReadScore(root),
                Summary = Truncate(ReadString(root, "summary"), MaxSummaryChars),
                MatchedSkills = ReadList(root, "matched_skills", MatchPrompt.MaxSkills),
                MissingSkills = ReadList(root, "missing_skills", MatchPrompt.MaxSkills),
                Suggestions = ReadList(root, "suggestions", MatchPrompt.MaxSuggestions),
            };
        }
    }

    private static int ReadScore(JsonElement root)
    {
        var score = Required(root, "score");
        if (score.ValueKind != JsonValueKind.Number || !score.TryGetDouble(out var value))
            throw new InvalidModelOutputException("score must be a number.");
        if (value is < 0 or > 100 || double.IsNaN(value))
            throw new InvalidModelOutputException("score must be between 0 and 100.");
        return (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }

    private static string ReadString(JsonElement root, string name)
    {
        var element = Required(root, name);
        if (element.ValueKind != JsonValueKind.String) throw new InvalidModelOutputException($"{name} must be a string.");
        var text = element.GetString()!.Trim();
        if (text.Length == 0) throw new InvalidModelOutputException($"{name} must not be empty.");
        return text;
    }

    /// <summary>Trims items, drops empty ones and case-insensitive repeats, and keeps at most <paramref name="max"/>.</summary>
    private static IReadOnlyList<string> ReadList(JsonElement root, string name, int max)
    {
        var element = Required(root, name);
        if (element.ValueKind != JsonValueKind.Array) throw new InvalidModelOutputException($"{name} must be a list.");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<string>();
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) throw new InvalidModelOutputException($"{name} must only hold strings.");
            var text = Truncate(item.GetString()!.Trim(), MaxItemChars);
            if (text.Length > 0 && seen.Add(text)) items.Add(text);
            if (items.Count == max) break;
        }
        return items;
    }

    private static JsonElement Required(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
            ? value
            : throw new InvalidModelOutputException($"{name} is missing.");

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";
}
