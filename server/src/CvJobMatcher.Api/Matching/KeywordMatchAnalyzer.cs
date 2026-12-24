using System.Text.RegularExpressions;

namespace CvJobMatcher.Api.Matching;

/// <summary>
/// The mock mode: compares the two texts against <see cref="SkillCatalog"/> with plain keyword
/// matching. No AI, no network, no key. It gives the same answer every time, which is also what
/// makes it useful in CI and in the tests.
/// </summary>
public sealed partial class KeywordMatchAnalyzer(TimeSpan? delay = null) : IMatchAnalyzer
{
    // A short pause so the loading state in the client can be seen in the demo.
    private readonly TimeSpan _delay = delay ?? TimeSpan.FromMilliseconds(500);

    public string Source => "mock";

    public async Task<MatchResult> AnalyzeAsync(string cvText, string jobText, CancellationToken cancellationToken)
    {
        if (_delay > TimeSpan.Zero) await Task.Delay(_delay, cancellationToken);
        return Analyze(cvText, jobText);
    }

    internal static MatchResult Analyze(string cvText, string jobText)
    {
        // Skills first named under a "Nice to have" heading count half as much as required ones.
        var optionalFrom = OptionalSection().Match(jobText) is { Success: true } m ? m.Index : int.MaxValue;
        var wanted = SkillCatalog.Locate(jobText)
            .Select(f => (f.Skill, Weight: f.Index >= optionalFrom ? 0.5 : 1.0))
            .ToList();
        var offered = SkillCatalog.FindIn(cvText).ToHashSet();

        var matched = wanted.Where(w => offered.Contains(w.Skill)).Select(w => w.Skill.Name).Take(MatchPrompt.MaxSkills).ToList();
        var missing = wanted.Where(w => !offered.Contains(w.Skill)).Select(w => w.Skill.Name).Take(MatchPrompt.MaxSkills).ToList();

        if (wanted.Count == 0)
        {
            return new MatchResult
            {
                Score = 0,
                Summary = "Mock mode found no skills it knows in this job ad, so it can't score the match. " +
                          "Live mode with the Claude API reads any job ad.",
                MatchedSkills = [],
                MissingSkills = [],
                Suggestions = ["Paste a job ad that lists its required skills, or run the app in live mode."],
            };
        }

        var total = wanted.Sum(w => w.Weight);
        var covered = wanted.Where(w => offered.Contains(w.Skill)).Sum(w => w.Weight);
        var score = (int)Math.Round(100.0 * covered / total, MidpointRounding.AwayFromZero);
        return new MatchResult
        {
            Score = score,
            Summary = Summary(score, matched, missing),
            MatchedSkills = matched,
            MissingSkills = missing,
            Suggestions = Suggestions(matched, missing),
        };
    }

    private static string Summary(int score, List<string> matched, List<string> missing)
    {
        var fit = score switch
        {
            >= 80 => "a strong match",
            >= 50 => "a partial match",
            _ => "a weak match",
        };
        var text = $"Mock mode: the CV mentions {matched.Count} of the {matched.Count + missing.Count} skills " +
                   $"this job ad asks for, which makes it {fit}.";
        if (missing.Count > 0) text += $" The main gap is {string.Join(", ", missing.Take(3))}.";
        return text;
    }

    private static List<string> Suggestions(List<string> matched, List<string> missing)
    {
        var suggestions = missing.Take(3)
            .Select(s => $"If you have worked with {s}, add a bullet that says where and what you built with it.")
            .ToList();

        if (matched.Count > 0)
            suggestions.Add($"Name {string.Join(", ", matched.Take(3))} in your summary, since this job asks for them.");

        suggestions.Add("Add a number to your strongest bullet (users, speed, time saved) so the impact is clear.");
        return suggestions.Take(MatchPrompt.MaxSuggestions).ToList();
    }

    [GeneratedRegex(@"^\s*(nice to have|nice-to-have|bonus|preferred|good to have|tercihen|artı)", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex OptionalSection();
}
