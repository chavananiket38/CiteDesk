namespace CiteDesk.Api.Models
{
    public record CodeReviewRequest(string code, string language = "csharp");

    public record CodeReviewResponse(
        string Verdict,
        string[] Issues,
        string[] Suggestions,
        int ComplexityScore,
        string Summary
    );

    public record BugReportRequest(string description);

    public record BugSeverityResult(string severity, string summary);
}