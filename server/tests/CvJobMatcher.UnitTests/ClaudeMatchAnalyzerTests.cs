using CvJobMatcher.Api.Matching;
using Microsoft.Extensions.Logging.Abstractions;

namespace CvJobMatcher.UnitTests;

public class ClaudeMatchAnalyzerTests
{
    private const string ValidJson = """
        {"score": 64, "summary": "Decent fit.", "matched_skills": ["Angular"], "missing_skills": ["C#"], "suggestions": ["Add a .NET project."]}
        """;

    private static ClaudeMatchAnalyzer Analyzer(FakeModel model) => new(model, NullLogger<ClaudeMatchAnalyzer>.Instance);

    [Fact]
    public async Task Returns_the_parsed_result_when_the_first_answer_is_valid()
    {
        var model = new FakeModel(new ModelReply(ValidJson, "end_turn"));

        var result = await Analyzer(model).AnalyzeAsync("cv text", "job text", CancellationToken.None);

        result.Score.Should().Be(64);
        result.MissingSkills.Should().Equal("C#");
        model.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Sends_the_fixed_system_prompt_and_both_texts()
    {
        var model = new FakeModel(new ModelReply(ValidJson, "end_turn"));

        await Analyzer(model).AnalyzeAsync("Senior Angular developer", "Full stack role", CancellationToken.None);

        model.LastSystem.Should().Be(MatchPrompt.System);
        model.LastUserMessage.Should().Contain("Senior Angular developer").And.Contain("Full stack role");
    }

    [Theory]
    [InlineData("not json at all", "end_turn")]
    [InlineData("""{"score": 64}""", "end_turn")]
    [InlineData(null, "end_turn")]
    [InlineData(null, "schema_enforcement_failed")]
    public async Task Retries_once_when_the_answer_has_the_wrong_shape(string? firstText, string firstStop)
    {
        var model = new FakeModel(new ModelReply(firstText, firstStop), new ModelReply(ValidJson, "end_turn"));

        var result = await Analyzer(model).AnalyzeAsync("cv", "job", CancellationToken.None);

        result.Score.Should().Be(64);
        model.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Gives_up_with_a_readable_error_after_two_bad_answers()
    {
        var model = new FakeModel(new ModelReply("{oops", "end_turn"), new ModelReply("""{"score": 500}""", "end_turn"));

        var act = () => Analyzer(model).AnalyzeAsync("cv", "job", CancellationToken.None);

        var error = await act.Should().ThrowAsync<MatchException>();
        error.Which.StatusCode.Should().Be(502);
        error.Which.Message.Should().Contain("unexpected format");
        model.Calls.Should().Be(ClaudeMatchAnalyzer.MaxAttempts);
    }

    [Theory]
    [InlineData("refusal", "declined")]
    [InlineData("max_tokens", "cut off")]
    public async Task Does_not_retry_a_refusal_or_a_cut_off_answer(string stopReason, string message)
    {
        var model = new FakeModel(new ModelReply(null, stopReason), new ModelReply(ValidJson, "end_turn"));

        var act = () => Analyzer(model).AnalyzeAsync("cv", "job", CancellationToken.None);

        var error = await act.Should().ThrowAsync<MatchException>();
        error.Which.StatusCode.Should().Be(422);
        error.Which.Message.Should().Contain(message);
        model.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Passes_model_errors_through_unchanged()
    {
        var model = new FakeModel(new MatchException("The AI service is busy right now.", 503));

        var act = () => Analyzer(model).AnalyzeAsync("cv", "job", CancellationToken.None);

        (await act.Should().ThrowAsync<MatchException>()).Which.StatusCode.Should().Be(503);
    }

    /// <summary>Plays back the given replies in order, or throws the given error.</summary>
    private sealed class FakeModel : IMatchModel
    {
        private readonly Queue<ModelReply> _replies;
        private readonly Exception? _error;

        public FakeModel(params ModelReply[] replies) => _replies = new Queue<ModelReply>(replies);
        public FakeModel(Exception error) => (_replies, _error) = (new Queue<ModelReply>(), error);

        public int Calls { get; private set; }
        public string? LastSystem { get; private set; }
        public string? LastUserMessage { get; private set; }

        public Task<ModelReply> SendAsync(string system, string userMessage, CancellationToken cancellationToken)
        {
            Calls++;
            (LastSystem, LastUserMessage) = (system, userMessage);
            if (_error is not null) throw _error;
            return Task.FromResult(_replies.Dequeue());
        }
    }
}
