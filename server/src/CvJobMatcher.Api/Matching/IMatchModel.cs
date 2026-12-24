namespace CvJobMatcher.Api.Matching;

/// <summary>What came back from the model: the final text block and why it stopped.</summary>
public sealed record ModelReply(string? Text, string? StopReason);

/// <summary>
/// One request to the language model. Kept this thin so <see cref="ClaudeMatchAnalyzer"/>'s
/// retry and validation logic can be tested with a fake, without network calls or an API key.
/// </summary>
public interface IMatchModel
{
    Task<ModelReply> SendAsync(string system, string userMessage, CancellationToken cancellationToken);
}
