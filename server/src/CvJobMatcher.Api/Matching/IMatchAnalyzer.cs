namespace CvJobMatcher.Api.Matching;

public interface IMatchAnalyzer
{
    /// <summary>"claude" or "mock". Shown to the user, and live mode is the only one that is rate limited.</summary>
    string Source { get; }

    Task<MatchResult> AnalyzeAsync(string cvText, string jobText, CancellationToken cancellationToken);
}

/// <summary>A failure the user should see, with the HTTP status to send.</summary>
public sealed class MatchException(string message, int statusCode = StatusCodes.Status502BadGateway, Exception? inner = null)
    : Exception(message, inner)
{
    public int StatusCode { get; } = statusCode;
}
