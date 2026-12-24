using System.Text.RegularExpressions;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;

namespace CvJobMatcher.Api.Matching;

/// <summary>Sends the request to the Claude API with the official Anthropic SDK. The answer is
/// constrained by structured outputs to <see cref="MatchPrompt.Schema"/>.</summary>
public sealed partial class AnthropicMatchModel(
    AnthropicClient client,
    IOptions<MatchingOptions> options,
    ILogger<AnthropicMatchModel> logger) : IMatchModel
{
    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    public async Task<ModelReply> SendAsync(string system, string userMessage, CancellationToken cancellationToken)
    {
        BetaMessage response;
        try
        {
            response = await client.Beta.Messages.Create(BuildRequest(system, userMessage, options.Value), cancellationToken);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            throw new MatchException("The server has no valid Claude API key. Set ANTHROPIC_API_KEY, or run in mock mode.",
                StatusCodes.Status503ServiceUnavailable, ex);
        }
        catch (AnthropicRateLimitException ex)
        {
            throw new MatchException("The AI service is busy right now. Please try again in a minute.",
                StatusCodes.Status503ServiceUnavailable, ex);
        }
        catch (AnthropicServiceException ex)
        {
            logger.LogError(ex, "Claude request failed");
            throw new MatchException("The AI service returned an error. Please try again.", inner: ex);
        }

        // The last text block holds the JSON; earlier blocks can be thinking.
        var text = response.Content
            .Select(b => b.TryPickText(out var t) ? t.Text : null)
            .LastOrDefault(t => !string.IsNullOrWhiteSpace(t));

        logger.LogInformation("Claude answered with {StopReason}, {InputTokens} in / {OutputTokens} out tokens",
            response.StopReason?.Raw(), response.Usage.InputTokens, response.Usage.OutputTokens);

        return new ModelReply(text, response.StopReason?.Raw());
    }

    internal static MessageCreateParams BuildRequest(string system, string userMessage, MatchingOptions options)
    {
        var request = new MessageCreateParams
        {
            Model = options.Model,
            MaxTokens = 16000,
            System = system,
            OutputConfig = new BetaOutputConfig
            {
                Effort = ParseEffort(options.Effort),
                Format = new BetaJsonOutputFormat { Schema = MatchPrompt.Schema },
            },
            Messages =
            [
                new BetaUserMessageParam
                {
                    Content = new List<BetaContentBlockParam> { new BetaTextBlockParam { Text = userMessage } },
                },
            ],
        };

        // Newer models can re-serve a rare false-positive refusal on another model in the same call.
        return SupportsFallback(options.Model)
            ? request with { Betas = [FallbackBeta], Fallbacks = new Default() }
            : request;
    }

    internal static Effort ParseEffort(string? effort) => effort?.Trim().ToLowerInvariant() switch
    {
        "medium" => Effort.Medium,
        "high" => Effort.High,
        _ => Effort.Low,
    };

    internal static bool SupportsFallback(string model) => FallbackModels().IsMatch(model);

    [GeneratedRegex("^claude-(opus-5|sonnet-5-[56]|fable-5)")]
    private static partial Regex FallbackModels();
}
