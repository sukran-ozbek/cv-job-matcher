using CvJobMatcher.Api.Matching;

namespace CvJobMatcher.UnitTests;

public class SkillCatalogTests
{
    private static IEnumerable<string> Names(string text) => SkillCatalog.FindIn(text).Select(s => s.Name);

    [Theory]
    [InlineData("Experience with JavaScript", "JavaScript")]
    [InlineData("We use Java", "Java")]
    [InlineData("Built with ASP.NET Core", "ASP.NET Core")]
    [InlineData("csharp and dotnet", "C#", ".NET")]
    [InlineData("Angular/React", "Angular", "React")]
    [InlineData("(PostgreSQL)", "PostgreSQL")]
    [InlineData("Node.js.", "Node.js")]
    [InlineData("SQL  Server", "SQL", "SQL Server")]
    [InlineData("KUBERNETES and k8s", "Kubernetes")]
    [InlineData("GitHub Actions", "CI/CD", "Git")]
    public void Finds_skills_by_any_alias(string text, params string[] expected)
    {
        Names(text).Should().BeEquivalentTo(expected);
    }

    [Theory]
    [InlineData("javascript")]
    [InlineData("I love Google")]
    [InlineData("for the rest of the team")]
    [InlineData("excellent communicator")]
    [InlineData("node of the graph")]
    public void Does_not_match_inside_other_words(string text)
    {
        Names(text).Should().NotContain(new[] { "Java", "Go", "REST APIs", "Node.js" });
    }

    [Fact]
    public void Returns_each_skill_once_in_order_of_first_mention()
    {
        Names("Docker, then C#, then docker again and Docker").Should().Equal("Docker", "C#");
    }

    [Fact]
    public void Skill_names_are_unique()
    {
        SkillCatalog.All.Select(s => s.Name).Should().OnlyHaveUniqueItems();
    }
}
