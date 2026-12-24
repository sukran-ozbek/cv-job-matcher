using CvJobMatcher.Api.Infrastructure;
using CvJobMatcher.Api.Matching;
using CvJobMatcher.Api.Samples;
using Microsoft.Extensions.Options;

namespace CvJobMatcher.Api.Endpoints;

public sealed record MatchResponse(string Source, MatchResult Result, int? RemainingToday);

public sealed record StatusResponse(
    string Mode,
    string? Model,
    int MinInputChars,
    int MaxInputChars,
    int? DailyLimitPerVisitor,
    int? RemainingToday);

public static class MatchEndpoints
{
    public const string RateLimitPolicy = "match";

    public static void MapMatchApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/status", (HttpContext http, IMatchAnalyzer analyzer, DailyQuota quota, IOptions<MatchingOptions> options) =>
        {
            var live = IsLive(analyzer);
            return new StatusResponse(
                live ? "live" : "mock",
                live ? options.Value.Model : null,
                options.Value.MinInputChars,
                options.Value.MaxInputChars,
                live ? quota.PerVisitor : null,
                live ? quota.Remaining(Visitor(http)) : null);
        });

        api.MapGet("/samples", (SampleLibrary samples) => samples.All);

        api.MapPost("/match", Match).RequireRateLimiting(RateLimitPolicy);
    }

    private static async Task<IResult> Match(
        MatchRequest? request, HttpContext http, IMatchAnalyzer analyzer, DailyQuota quota,
        IOptions<MatchingOptions> options, ILoggerFactory loggers, CancellationToken ct)
    {
        if (request is null) return Error(400, "Send the CV and the job ad as JSON.");

        var errors = InputValidator.Validate(request, options.Value);
        if (errors.Count > 0)
            return Results.Json(new { error = errors.Values.First(), fields = errors }, statusCode: StatusCodes.Status400BadRequest);

        // Only live mode costs money, so only live mode counts against the daily limit.
        var live = IsLive(analyzer);
        var visitor = Visitor(http);
        int? remaining = null;
        if (live)
        {
            var take = quota.TryTake(visitor);
            if (!take.Allowed)
            {
                return Error(429, take.HitLimit == QuotaLimit.Global
                    ? "The demo has reached today's total limit. Please try again tomorrow."
                    : "You've used today's free analyses. Please try again tomorrow.");
            }
            remaining = take.Remaining;
        }

        try
        {
            var result = await analyzer.AnalyzeAsync(request.CvText!, request.JobText!, ct);
            return Results.Ok(new MatchResponse(analyzer.Source, result, remaining));
        }
        catch (MatchException ex)
        {
            // A failed analysis doesn't use up the visitor's allowance.
            if (live) quota.Refund(visitor);
            loggers.CreateLogger(nameof(MatchEndpoints)).LogWarning("Match failed with {Status}: {Message}", ex.StatusCode, ex.Message);
            return Error(ex.StatusCode, ex.Message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            if (live) quota.Refund(visitor);
            return Results.Empty;
        }
    }

    private static bool IsLive(IMatchAnalyzer analyzer) => analyzer.Source != "mock";

    public static string Visitor(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static IResult Error(int status, string message) => Results.Json(new { error = message }, statusCode: status);
}
