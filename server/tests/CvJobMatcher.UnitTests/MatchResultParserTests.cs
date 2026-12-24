using CvJobMatcher.Api.Matching;

namespace CvJobMatcher.UnitTests;

public class MatchResultParserTests
{
    private const string Valid = """
        {
          "score": 72,
          "summary": "  A good fit with one gap.  ",
          "matched_skills": ["C#", "ASP.NET Core"],
          "missing_skills": ["Kubernetes"],
          "suggestions": ["Put the API project first."]
        }
        """;

    [Fact]
    public void Parses_a_valid_answer()
    {
        var result = MatchResultParser.Parse(Valid);

        result.Score.Should().Be(72);
        result.Summary.Should().Be("A good fit with one gap.");
        result.MatchedSkills.Should().Equal("C#", "ASP.NET Core");
        result.MissingSkills.Should().Equal("Kubernetes");
        result.Suggestions.Should().Equal("Put the API project first.");
    }

    [Fact]
    public void Rounds_a_decimal_score()
    {
        MatchResultParser.Parse(Valid.Replace("72", "72.5")).Score.Should().Be(73);
    }

    [Fact]
    public void Trims_drops_empty_items_and_removes_repeats_ignoring_case()
    {
        var json = Valid.Replace("""["C#", "ASP.NET Core"]""", """[" C# ", "", "c#", "ASP.NET Core", "   "]""");

        MatchResultParser.Parse(json).MatchedSkills.Should().Equal("C#", "ASP.NET Core");
    }

    [Fact]
    public void Keeps_at_most_the_allowed_number_of_items()
    {
        var many = string.Join(", ", Enumerable.Range(1, 30).Select(i => $"\"Skill {i}\""));
        var tips = string.Join(", ", Enumerable.Range(1, 10).Select(i => $"\"Tip {i}\""));
        var json = Valid
            .Replace("""["Kubernetes"]""", $"[{many}]")
            .Replace("""["Put the API project first."]""", $"[{tips}]");

        var result = MatchResultParser.Parse(json);

        result.MissingSkills.Should().HaveCount(MatchPrompt.MaxSkills);
        result.Suggestions.Should().HaveCount(MatchPrompt.MaxSuggestions);
    }

    [Fact]
    public void Shortens_a_very_long_summary()
    {
        var json = Valid.Replace("  A good fit with one gap.  ", new string('a', 5_000));

        MatchResultParser.Parse(json).Summary.Length.Should().BeLessThanOrEqualTo(1_000);
    }

    [Theory]
    [InlineData(null, "empty")]
    [InlineData("", "empty")]
    [InlineData("   ", "empty")]
    [InlineData("{ \"score\": 70, ", "not valid JSON")]
    [InlineData("Here is the result: {}", "not valid JSON")]
    [InlineData("[1, 2, 3]", "not a JSON object")]
    public void Rejects_an_answer_that_is_not_a_json_object(string? json, string reason)
    {
        var act = () => MatchResultParser.Parse(json);

        act.Should().Throw<InvalidModelOutputException>().WithMessage($"*{reason}*");
    }

    [Theory]
    [InlineData("score")]
    [InlineData("summary")]
    [InlineData("matched_skills")]
    [InlineData("missing_skills")]
    [InlineData("suggestions")]
    public void Rejects_an_answer_with_a_missing_field(string field)
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(Valid)!.AsObject();
        json.Remove(field);

        var act = () => MatchResultParser.Parse(json.ToJsonString());

        act.Should().Throw<InvalidModelOutputException>().WithMessage($"{field} is missing.");
    }

    [Fact]
    public void Treats_a_null_field_as_missing()
    {
        var act = () => MatchResultParser.Parse(Valid.Replace("\"  A good fit with one gap.  \"", "null"));

        act.Should().Throw<InvalidModelOutputException>().WithMessage("summary is missing.");
    }

    [Theory]
    [InlineData("101")]
    [InlineData("-1")]
    [InlineData("\"72\"")]
    public void Rejects_a_score_outside_0_to_100_or_of_the_wrong_type(string score)
    {
        var act = () => MatchResultParser.Parse(Valid.Replace("72", score));

        act.Should().Throw<InvalidModelOutputException>().WithMessage("score must be*");
    }

    [Fact]
    public void Rejects_a_list_with_items_that_are_not_strings()
    {
        var act = () => MatchResultParser.Parse(Valid.Replace("""["Kubernetes"]""", """["Kubernetes", 3]"""));

        act.Should().Throw<InvalidModelOutputException>().WithMessage("missing_skills must only hold strings.");
    }

    [Fact]
    public void Rejects_a_list_that_is_a_string()
    {
        var act = () => MatchResultParser.Parse(Valid.Replace("""["Kubernetes"]""", "\"Kubernetes\""));

        act.Should().Throw<InvalidModelOutputException>().WithMessage("missing_skills must be a list.");
    }

    [Fact]
    public void Rejects_an_empty_summary()
    {
        var act = () => MatchResultParser.Parse(Valid.Replace("  A good fit with one gap.  ", "  "));

        act.Should().Throw<InvalidModelOutputException>().WithMessage("summary must not be empty.");
    }
}
