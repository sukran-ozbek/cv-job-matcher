using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CvJobMatcher.Api.Samples;

namespace CvJobMatcher.IntegrationTests;

public class MatchApiTests(MatcherApiFactory factory) : IClassFixture<MatcherApiFactory>
{
    private static readonly string Cv = "Backend developer with five years of C#, ASP.NET Core and PostgreSQL experience.";
    private static readonly string Job = "We need a developer with C#, ASP.NET Core, PostgreSQL, Docker and Kubernetes.";

    [Fact]
    public async Task Status_reports_mock_mode_without_a_model_or_limit()
    {
        var status = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/status");

        status.GetProperty("mode").GetString().Should().Be("mock");
        status.GetProperty("model").ValueKind.Should().Be(JsonValueKind.Null);
        status.GetProperty("dailyLimitPerVisitor").ValueKind.Should().Be(JsonValueKind.Null);
        status.GetProperty("maxInputChars").GetInt32().Should().Be(12_000);
    }

    [Fact]
    public async Task Samples_are_listed_with_both_texts()
    {
        var samples = await factory.CreateClient().GetFromJsonAsync<List<Sample>>("/api/samples", JsonSerializerOptions.Web);

        samples.Should().HaveCount(3);
        samples!.Should().OnlyContain(s => s.Cv.Length > 200 && s.Job.Length > 200 && s.Id.Length > 0);
    }

    [Fact]
    public async Task Match_returns_a_scored_result_in_mock_mode()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/match", new { cvText = Cv, jobText = Job });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("source").GetString().Should().Be("mock");
        body.GetProperty("remainingToday").ValueKind.Should().Be(JsonValueKind.Null);

        var result = body.GetProperty("result");
        result.GetProperty("score").GetInt32().Should().Be(60);
        result.GetProperty("missingSkills").EnumerateArray().Select(e => e.GetString()).Should().Equal("Docker", "Kubernetes");
        result.GetProperty("suggestions").GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Match_rejects_empty_and_short_texts_with_a_message_per_field()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/match", new { cvText = "too short", jobText = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("error").GetString().Should().Contain("too short");
        body.GetProperty("fields").GetProperty("jobText").GetString().Should().Be("Paste the job ad text.");
    }

    [Fact]
    public async Task Match_rejects_a_text_over_the_limit()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/match", new { cvText = new string('a', 12_001), jobText = Job });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString().Should().Contain("too long");
    }

    [Fact]
    public async Task Match_rejects_a_body_that_is_not_json()
    {
        var response = await factory.CreateClient().PostAsync("/api/match", new StringContent("hello", System.Text.Encoding.UTF8, "text/plain"));

        ((int)response.StatusCode).Should().BeInRange(400, 415);
    }

    [Fact]
    public async Task Health_and_unknown_api_paths()
    {
        var client = factory.CreateClient();

        (await client.GetStringAsync("/health")).Should().Contain("Healthy");
        var missing = await client.GetAsync("/api/nothing-here");
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await missing.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString().Should().Be("Not found.");
    }

    [Fact]
    public async Task Responses_carry_basic_security_headers()
    {
        var response = await factory.CreateClient().GetAsync("/api/status");

        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().Equal("DENY");
    }
}
