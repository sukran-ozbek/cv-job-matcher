using CvJobMatcher.Api.Matching;
using CvJobMatcher.Api.Samples;

namespace CvJobMatcher.UnitTests;

public class KeywordMatchAnalyzerTests
{
    [Fact]
    public void Scores_the_share_of_required_skills_the_cv_shows()
    {
        var result = KeywordMatchAnalyzer.Analyze(
            cvText: "Five years of C# and PostgreSQL.",
            jobText: "Requirements: C#, PostgreSQL, Docker and Kubernetes.");

        result.Score.Should().Be(50);
        result.MatchedSkills.Should().Equal("C#", "PostgreSQL");
        result.MissingSkills.Should().Equal("Docker", "Kubernetes");
    }

    [Fact]
    public void Counts_nice_to_have_skills_half()
    {
        var result = KeywordMatchAnalyzer.Analyze(
            cvText: "I build APIs in C#.",
            jobText: "Requirements\n- C#\n\nNice to have\n- Docker\n- Kubernetes");

        // 1 of (1 + 0.5 + 0.5) = 50%
        result.Score.Should().Be(50);
        result.MissingSkills.Should().Equal("Docker", "Kubernetes");
    }

    [Fact]
    public void Lists_missing_skills_in_the_order_the_job_ad_names_them()
    {
        var result = KeywordMatchAnalyzer.Analyze("Nothing relevant here.", "We use Kubernetes, Angular and Redis.");

        result.MissingSkills.Should().Equal("Kubernetes", "Angular", "Redis");
    }

    [Fact]
    public void Returns_zero_and_says_why_when_the_job_ad_names_no_known_skill()
    {
        var result = KeywordMatchAnalyzer.Analyze("I am a C# developer.", "We are hiring a friendly team player.");

        result.Score.Should().Be(0);
        result.MatchedSkills.Should().BeEmpty();
        result.MissingSkills.Should().BeEmpty();
        result.Summary.Should().Contain("no skills it knows");
        result.Suggestions.Should().NotBeEmpty();
    }

    [Fact]
    public void Suggests_showing_missing_skills_without_claiming_them()
    {
        var result = KeywordMatchAnalyzer.Analyze("C# developer.", "C#, Redis and Kafka.");

        result.Suggestions.Should().Contain(s => s.StartsWith("If you have worked with Redis"));
        result.Suggestions.Count.Should().BeLessThanOrEqualTo(MatchPrompt.MaxSuggestions);
        result.Summary.Should().StartWith("Mock mode:");
    }

    [Fact]
    public void Gives_the_same_answer_every_time()
    {
        var sample = new SampleLibrary().All[0];

        KeywordMatchAnalyzer.Analyze(sample.Cv, sample.Job)
            .Should().BeEquivalentTo(KeywordMatchAnalyzer.Analyze(sample.Cv, sample.Job));
    }

    [Fact]
    public void Ranks_the_samples_from_strong_to_weak()
    {
        var scores = new SampleLibrary().All.Select(s => KeywordMatchAnalyzer.Analyze(s.Cv, s.Job).Score).ToList();

        scores[0].Should().BeGreaterThanOrEqualTo(80);
        scores.Should().BeInDescendingOrder();
        scores[^1].Should().BeLessThan(50);
    }

    [Fact]
    public async Task Works_through_the_analyzer_interface()
    {
        IMatchAnalyzer analyzer = new KeywordMatchAnalyzer(TimeSpan.Zero);

        var result = await analyzer.AnalyzeAsync("Angular developer", "Angular role", CancellationToken.None);

        analyzer.Source.Should().Be("mock");
        result.Score.Should().Be(100);
    }
}
