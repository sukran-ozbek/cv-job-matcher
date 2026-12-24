using CvJobMatcher.Api.Matching;

namespace CvJobMatcher.UnitTests;

public class InputValidatorTests
{
    private static readonly MatchingOptions Options = new() { MinInputChars = 10, MaxInputChars = 100 };
    private static readonly string Ok = new('a', 50);

    [Fact]
    public void Accepts_two_texts_within_the_limits()
    {
        InputValidator.Validate(new MatchRequest(Ok, Ok), Options).Should().BeEmpty();
    }

    [Fact]
    public void Reports_every_field_that_is_wrong()
    {
        var errors = InputValidator.Validate(new MatchRequest(null, "   "), Options);

        errors.Should().ContainKey("cvText").WhoseValue.Should().Be("Paste the CV text.");
        errors.Should().ContainKey("jobText").WhoseValue.Should().Be("Paste the job ad text.");
    }

    [Fact]
    public void Rejects_text_that_is_too_short_after_trimming()
    {
        InputValidator.Validate(new MatchRequest("   short   ", Ok), Options)["cvText"].Should().Contain("too short");
    }

    [Fact]
    public void Rejects_text_that_is_too_long()
    {
        InputValidator.Validate(new MatchRequest(Ok, new string('b', 101)), Options)["jobText"].Should().Contain("too long");
    }
}
