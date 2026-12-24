using CvJobMatcher.Api.Infrastructure;
using CvJobMatcher.Api.Matching;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CvJobMatcher.IntegrationTests;

/// <summary>
/// The real app with no API key, so it starts in mock mode. A test can swap in a fake "live"
/// analyzer to check the daily limit, which only applies to live mode. No test calls the Claude API.
/// </summary>
public sealed class MatcherApiFactory : WebApplicationFactory<Program>
{
    public IMatchAnalyzer? LiveAnalyzer { get; init; }
    public int PerVisitorLimit { get; init; } = 10;
    public int BurstLimitPerMinute { get; init; } = 1_000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ANTHROPIC_API_KEY", "");
        builder.UseSetting("Matching:Mode", "Mock");
        builder.UseSetting("Matching:BurstLimitPerMinute", BurstLimitPerMinute.ToString());
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DailyQuota>();
            services.AddSingleton(new DailyQuota(PerVisitorLimit, 1_000, TimeProvider.System));
            services.RemoveAll<IMatchAnalyzer>();
            services.AddSingleton(LiveAnalyzer ?? new KeywordMatchAnalyzer(TimeSpan.Zero));
        });
    }
}

/// <summary>Stands in for Claude: returns a fixed result, or fails when told to.</summary>
public sealed class FakeLiveAnalyzer : IMatchAnalyzer
{
    public bool Fail { get; set; }
    public int Calls { get; private set; }
    public string Source => "claude";

    public Task<MatchResult> AnalyzeAsync(string cvText, string jobText, CancellationToken cancellationToken)
    {
        Calls++;
        if (Fail) throw new MatchException("The AI service returned an error. Please try again.");
        return Task.FromResult(new MatchResult
        {
            Score = 77,
            Summary = "A fake live answer.",
            MatchedSkills = ["C#"],
            MissingSkills = ["Kafka"],
            Suggestions = ["Add Kafka if you have used it."],
        });
    }
}
