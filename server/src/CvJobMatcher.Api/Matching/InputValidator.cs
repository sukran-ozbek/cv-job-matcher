namespace CvJobMatcher.Api.Matching;

public sealed record MatchRequest(string? CvText, string? JobText);

public static class InputValidator
{
    /// <summary>Field name to message, empty when the request is fine.</summary>
    public static Dictionary<string, string> Validate(MatchRequest request, MatchingOptions options)
    {
        var errors = new Dictionary<string, string>();
        Check(errors, "cvText", "CV", request.CvText, options);
        Check(errors, "jobText", "job ad", request.JobText, options);
        return errors;
    }

    private static void Check(Dictionary<string, string> errors, string field, string label, string? text, MatchingOptions options)
    {
        var length = text?.Trim().Length ?? 0;
        if (length == 0) errors[field] = $"Paste the {label} text.";
        else if (length < options.MinInputChars) errors[field] = $"The {label} is too short to compare (at least {options.MinInputChars} characters).";
        else if (length > options.MaxInputChars) errors[field] = $"The {label} is too long (at most {options.MaxInputChars:N0} characters).";
    }
}
