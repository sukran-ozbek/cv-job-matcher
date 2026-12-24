namespace CvJobMatcher.Api.Matching;

/// <summary>Asks Claude for the match and checks the answer. A refusal or an answer in the wrong
/// shape is never shown as a result: a bad shape is retried once, then reported as an error.</summary>
public sealed class ClaudeMatchAnalyzer(IMatchModel model, ILogger<ClaudeMatchAnalyzer> logger) : IMatchAnalyzer
{
    public const int MaxAttempts = 2;

    public string Source => "claude";

    public async Task<MatchResult> AnalyzeAsync(string cvText, string jobText, CancellationToken cancellationToken)
    {
        var userMessage = MatchPrompt.BuildUserMessage(cvText, jobText);

        for (var attempt = 1; ; attempt++)
        {
            var reply = await model.SendAsync(MatchPrompt.System, userMessage, cancellationToken);

            switch (reply.StopReason)
            {
                case "refusal":
                    throw new MatchException("The AI declined to compare these texts.", StatusCodes.Status422UnprocessableEntity);
                case "max_tokens":
                    throw new MatchException("The AI answer was cut off. Try shorter texts.", StatusCodes.Status422UnprocessableEntity);
            }

            try
            {
                if (reply.StopReason == "schema_enforcement_failed")
                    throw new InvalidModelOutputException("The model could not follow the schema.");
                return MatchResultParser.Parse(reply.Text);
            }
            catch (InvalidModelOutputException ex) when (attempt < MaxAttempts)
            {
                // Only the reason is logged, never the CV, the job ad or the answer.
                logger.LogWarning("Unexpected model output ({Reason}), retrying once", ex.Message);
            }
            catch (InvalidModelOutputException ex)
            {
                logger.LogError("Unexpected model output again ({Reason}), giving up", ex.Message);
                throw new MatchException("The AI answer came back in an unexpected format. Please try again.", inner: ex);
            }
        }
    }
}
