using System.Text.RegularExpressions;

namespace CvJobMatcher.Api.Matching;

/// <summary>A skill the keyword matcher knows, with the spellings that count as the same skill.</summary>
public sealed record Skill(string Name, params string[] Aliases);

/// <summary>
/// The fixed list of skills the mock mode can recognise. It is deliberately small and plain:
/// mock mode exists so the app runs without an API key, not to compete with the model.
/// </summary>
public static class SkillCatalog
{
    public static IReadOnlyList<Skill> All { get; } =
    [
        new("C#", "c#", "csharp", "c sharp"),
        new(".NET", ".net", "dotnet", ".net core", ".net 8", ".net 9", ".net 10"),
        new("ASP.NET Core", "asp.net core", "asp.net", "web api", "minimal api", "minimal apis"),
        new("Entity Framework Core", "entity framework", "ef core"),
        new("SQL", "sql", "t-sql"),
        new("PostgreSQL", "postgresql", "postgres"),
        new("SQL Server", "sql server", "mssql"),
        new("MongoDB", "mongodb", "mongo"),
        new("Redis", "redis"),
        new("Angular", "angular"),
        new("React", "react", "react.js", "reactjs"),
        new("Vue.js", "vue", "vue.js", "vuejs"),
        new("TypeScript", "typescript"),
        new("JavaScript", "javascript", "es6"),
        new("HTML", "html", "html5"),
        new("CSS", "css", "scss", "sass"),
        new("RxJS", "rxjs"),
        new("Node.js", "node.js", "nodejs"),
        new("Python", "python"),
        new("Java", "java"),
        new("Go", "golang"),
        new("REST APIs", "restful", "rest api", "rest apis", "rest services"),
        new("GraphQL", "graphql"),
        new("SignalR", "signalr"),
        new("Microservices", "microservice", "microservices"),
        new("Docker", "docker", "containers", "containerization"),
        new("Kubernetes", "kubernetes", "k8s"),
        new("Azure", "azure"),
        new("AWS", "aws", "amazon web services"),
        new("CI/CD", "ci/cd", "ci cd", "continuous integration", "github actions", "azure devops pipelines"),
        new("Git", "git", "github", "gitlab"),
        new("Unit testing", "unit test", "unit tests", "unit testing", "xunit", "nunit", "jest", "vitest", "tdd"),
        new("RabbitMQ", "rabbitmq"),
        new("Kafka", "kafka"),
        new("Linux", "linux"),
        new("Agile / Scrum", "agile", "scrum", "kanban"),
        new("Figma", "figma"),
        new("Power BI", "power bi"),
        new("Machine learning", "machine learning", "ml models"),
        new("LLM integration", "llm", "llms", "openai", "claude api", "large language model", "large language models"),
        new("English", "english"),
    ];

    /// <summary>Skills mentioned in the text, in the order they first appear.</summary>
    public static IReadOnlyList<Skill> FindIn(string text) => Locate(text).Select(f => f.Skill).ToList();

    /// <summary>Each skill mentioned in the text with the position of its first mention.</summary>
    public static IReadOnlyList<(Skill Skill, int Index)> Locate(string text) => Patterns
        .Select(p => (p.Skill, Match: p.Pattern.Match(text)))
        .Where(x => x.Match.Success)
        .OrderBy(x => x.Match.Index)
        .Select(x => (x.Skill, x.Match.Index))
        .ToList();

    // One pattern per skill. An alias only counts as a whole term: "java" must not match
    // "javascript" and ".net" must not match the end of "asp.net", but "Angular/React" holds both.
    private static readonly (Skill Skill, Regex Pattern)[] Patterns = All
        .Select(s => (s, new Regex(
            $@"(?<![\p{{L}}\p{{Nd}}#+]){Alternation(s)}(?![\p{{L}}\p{{Nd}}#+])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled)))
        .ToArray();

    private static string Alternation(Skill skill) =>
        "(?:" + string.Join("|", skill.Aliases.OrderByDescending(a => a.Length).Select(a => Regex.Escape(a).Replace(@"\ ", @"\s+"))) + ")";
}
