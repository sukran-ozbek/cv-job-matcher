using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CvJobMatcher.IntegrationTests;

/// <summary>Each test builds its own app, so the counters start at zero.</summary>
public class LimitTests
{
    private static readonly object Body = new
    {
        cvText = "Backend developer with five years of C#, ASP.NET Core and PostgreSQL experience.",
        jobText = "We need a developer with C#, ASP.NET Core, PostgreSQL, Docker and Kubernetes.",
    };

    [Fact]
    public async Task Live_mode_counts_down_the_daily_allowance_and_then_says_no()
    {
        var live = new FakeLiveAnalyzer();
        using var factory = new MatcherApiFactory { LiveAnalyzer = live, PerVisitorLimit = 2 };
        var client = factory.CreateClient();

        var status = await client.GetFromJsonAsync<JsonElement>("/api/status");
        status.GetProperty("mode").GetString().Should().Be("live");
        status.GetProperty("remainingToday").GetInt32().Should().Be(2);

        var first = await (await client.PostAsJsonAsync("/api/match", Body)).Content.ReadFromJsonAsync<JsonElement>();
        first.GetProperty("source").GetString().Should().Be("claude");
        first.GetProperty("remainingToday").GetInt32().Should().Be(1);

        (await client.PostAsJsonAsync("/api/match", Body)).StatusCode.Should().Be(HttpStatusCode.OK);

        var third = await client.PostAsJsonAsync("/api/match", Body);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await third.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString().Should().Contain("today's free analyses");
        live.Calls.Should().Be(2);
    }

    [Fact]
    public async Task A_failed_live_analysis_does_not_use_up_the_allowance()
    {
        var live = new FakeLiveAnalyzer { Fail = true };
        using var factory = new MatcherApiFactory { LiveAnalyzer = live, PerVisitorLimit = 1 };
        var client = factory.CreateClient();

        var failed = await client.PostAsJsonAsync("/api/match", Body);
        failed.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await failed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString().Should().Contain("try again");

        live.Fail = false;
        (await client.PostAsJsonAsync("/api/match", Body)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Mock_mode_is_not_counted_against_the_daily_allowance()
    {
        using var factory = new MatcherApiFactory { PerVisitorLimit = 1 };
        var client = factory.CreateClient();

        for (var i = 0; i < 3; i++)
            (await client.PostAsJsonAsync("/api/match", Body)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Too_many_requests_in_a_minute_are_turned_away_in_every_mode()
    {
        using var factory = new MatcherApiFactory { BurstLimitPerMinute = 2 };
        var client = factory.CreateClient();

        (await client.PostAsJsonAsync("/api/match", Body)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.PostAsJsonAsync("/api/match", Body)).StatusCode.Should().Be(HttpStatusCode.OK);

        var third = await client.PostAsJsonAsync("/api/match", Body);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await third.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString().Should().Contain("wait a minute");
    }
}
