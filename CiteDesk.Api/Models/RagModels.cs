namespace CiteDesk.Api.Models
{
    public class RagModels
    {
        public record IngestRequest(string DocumentName, string Content);
        public record AskRequest(string Question);
        public record AskResponse(string Answer, string[] Sources);
    }
}