namespace CvJobMatcher.Api.Matching;

/// <summary>How well a CV fits a job ad. Produced by Claude in live mode and by the keyword
/// matcher in mock mode; the client can't tell them apart except by the response's source.</summary>
public sealed record MatchResult
{
    /// <summary>0 to 100.</summary>
    public required int Score { get; init; }

    /// <summary>Two or three sentences for the candidate.</summary>
    public required string Summary { get; init; }

    /// <summary>Skills the job asks for that the CV shows.</summary>
    public required IReadOnlyList<string> MatchedSkills { get; init; }

    /// <summary>Skills the job asks for that the CV doesn't show.</summary>
    public required IReadOnlyList<string> MissingSkills { get; init; }

    /// <summary>Concrete edits to the CV for this job.</summary>
    public required IReadOnlyList<string> Suggestions { get; init; }
}
