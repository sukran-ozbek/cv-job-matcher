namespace CvJobMatcher.Api.Matching;

public enum MatchingMode
{
    /// <summary>Live when ANTHROPIC_API_KEY is set, otherwise mock.</summary>
    Auto,
    /// <summary>The offline keyword matcher. No API calls, no key, no cost.</summary>
    Mock,
    /// <summary>Every request goes to Claude.</summary>
    Live,
}

public sealed class MatchingOptions
{
    public const string Section = "Matching";

    public MatchingMode Mode { get; set; } = MatchingMode.Auto;
    public string Model { get; set; } = "claude-opus-5-6";

    /// <summary>low, medium or high. Low is plenty for comparing two short texts and keeps cost and wait down.</summary>
    public string Effort { get; set; } = "low";

    public int MaxInputChars { get; set; } = 12_000;
    public int MinInputChars { get; set; } = 50;

    /// <summary>Live analyses per visitor per UTC day.</summary>
    public int DailyLimitPerVisitor { get; set; } = 10;

    /// <summary>Live analyses for the whole site per UTC day.</summary>
    public int DailyLimitGlobal { get; set; } = 200;

    /// <summary>Analyses per visitor per minute, in every mode, so nobody can hammer the endpoint.</summary>
    public int BurstLimitPerMinute { get; set; } = 5;

    public MatchingMode ResolveMode(string? apiKey) => Mode switch
    {
        MatchingMode.Auto => string.IsNullOrWhiteSpace(apiKey) ? MatchingMode.Mock : MatchingMode.Live,
        var m => m,
    };
}
