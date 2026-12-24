using Anthropic.Models.Beta.Messages;
using CvJobMatcher.Api.Matching;

namespace CvJobMatcher.UnitTests;

public class AnthropicMatchModelTests
{
    [Fact]
    public void Builds_a_structured_output_request_with_the_configured_model_and_effort()
    {
        var options = new MatchingOptions { Model = "claude-opus-5-6", Effort = "medium" };

        var request = AnthropicMatchModel.BuildRequest("system text", "user text", options);

        request.Model.Raw().Should().Be("claude-opus-5-6");
        request.OutputConfig!.Effort!.Raw().Should().Be("medium");
        request.OutputConfig.Format.Should().NotBeNull();
        request.Messages.Should().ContainSingle();
    }

    [Theory]
    [InlineData("claude-opus-5-6", true)]
    [InlineData("claude-sonnet-5-6", true)]
    [InlineData("claude-fable-5-2", true)]
    [InlineData("claude-haiku-5-5", false)]
    [InlineData("claude-opus-4-8", false)]
    public void Turns_on_refusal_fallbacks_only_for_models_that_support_them(string model, bool expected)
    {
        AnthropicMatchModel.SupportsFallback(model).Should().Be(expected);

        var request = AnthropicMatchModel.BuildRequest("s", "u", new MatchingOptions { Model = model });
        (request.Betas is { Count: > 0 }).Should().Be(expected);
    }

    [Theory]
    [InlineData("low", Effort.Low)]
    [InlineData(" HIGH ", Effort.High)]
    [InlineData("medium", Effort.Medium)]
    [InlineData("something else", Effort.Low)]
    [InlineData(null, Effort.Low)]
    public void Reads_the_effort_setting_and_falls_back_to_low(string? setting, Effort expected)
    {
        AnthropicMatchModel.ParseEffort(setting).Should().Be(expected);
    }

    [Theory]
    [InlineData(MatchingMode.Auto, null, MatchingMode.Mock)]
    [InlineData(MatchingMode.Auto, "  ", MatchingMode.Mock)]
    [InlineData(MatchingMode.Auto, "sk-test", MatchingMode.Live)]
    [InlineData(MatchingMode.Mock, "sk-test", MatchingMode.Mock)]
    [InlineData(MatchingMode.Live, null, MatchingMode.Live)]
    public void Picks_live_mode_only_when_a_key_is_set_or_live_is_forced(MatchingMode configured, string? key, MatchingMode expected)
    {
        new MatchingOptions { Mode = configured }.ResolveMode(key).Should().Be(expected);
    }
}
