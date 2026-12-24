using System.Threading.RateLimiting;
using Anthropic;
using CvJobMatcher.Api.Endpoints;
using CvJobMatcher.Api.Infrastructure;
using CvJobMatcher.Api.Matching;
using CvJobMatcher.Api.Samples;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<MatchingOptions>(builder.Configuration.GetSection(MatchingOptions.Section));
builder.Services.AddProblemDetails();

// CV and job ad together stay far below this; it stops anyone posting megabytes.
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 256 * 1024);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SampleLibrary>();
builder.Services.AddSingleton(sp =>
{
    var o = sp.GetRequiredService<IOptions<MatchingOptions>>().Value;
    return new DailyQuota(o.DailyLimitPerVisitor, o.DailyLimitGlobal, sp.GetRequiredService<TimeProvider>());
});

// Live mode asks Claude; mock mode uses the offline keyword matcher. The key is read by the
// SDK from ANTHROPIC_API_KEY (environment or user-secrets) and is never logged or returned.
var matching = builder.Configuration.GetSection(MatchingOptions.Section).Get<MatchingOptions>() ?? new();
var mode = matching.ResolveMode(builder.Configuration["ANTHROPIC_API_KEY"]);
if (mode == MatchingMode.Live)
{
    var apiKey = builder.Configuration["ANTHROPIC_API_KEY"];
    builder.Services.AddSingleton(_ => string.IsNullOrWhiteSpace(apiKey) ? new AnthropicClient() : new AnthropicClient { ApiKey = apiKey });
    builder.Services.AddSingleton<IMatchModel, AnthropicMatchModel>();
    builder.Services.AddSingleton<IMatchAnalyzer, ClaudeMatchAnalyzer>();
}
else
{
    builder.Services.AddSingleton<IMatchAnalyzer>(new KeywordMatchAnalyzer());
}

// A short burst limit on top of the daily quota, per visitor, in every mode.
builder.Services.AddRateLimiter(o =>
{
    var burst = Math.Max(1, matching.BurstLimitPerMinute);
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(MatchEndpoints.RateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
        MatchEndpoints.Visitor(http),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = burst, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.OnRejected = async (context, ct) =>
        await context.HttpContext.Response.WriteAsJsonAsync(new { error = "Too many requests. Please wait a minute." }, ct);
});

// On hosts that put a proxy in front of the app (Render, Fly.io, Azure), the visitor's IP
// arrives in X-Forwarded-For. Trust it only when configured, or anyone could fake it.
var trustProxy = builder.Configuration.GetValue<bool>("Proxy:TrustForwardedHeaders");
if (trustProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (trustProxy) app.UseForwardedHeaders();

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { error = "Something went wrong on the server. Please try again." });
}));

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    await next();
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
app.MapMatchApi();

// Unknown API paths get a JSON 404; any other path is the Angular app, whose build is
// copied into wwwroot in the Docker image.
app.MapFallback("/api/{**path}", () => Results.Json(new { error = "Not found." }, statusCode: StatusCodes.Status404NotFound));
app.MapFallbackToFile("index.html");

app.Logger.LogInformation("CV Job Matcher is running in {Mode} mode", mode == MatchingMode.Live ? "live" : "mock");
app.Run();

public partial class Program;
