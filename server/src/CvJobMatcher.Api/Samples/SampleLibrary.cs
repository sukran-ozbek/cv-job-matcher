using System.Text.Json;

namespace CvJobMatcher.Api.Samples;

/// <summary>A made-up CV and job ad to try the app with. None of the people or companies are real.</summary>
public sealed record Sample(string Id, string Title, string Description, string Cv, string Job);

public sealed class SampleLibrary
{
    private const string ResourceName = "CvJobMatcher.Api.Samples.samples.json";

    public IReadOnlyList<Sample> All { get; }

    public SampleLibrary()
    {
        using var stream = typeof(SampleLibrary).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        All = JsonSerializer.Deserialize<List<Sample>>(stream, JsonSerializerOptions.Web)
              ?? throw new InvalidOperationException("The samples file is empty.");
    }
}
