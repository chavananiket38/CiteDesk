namespace CiteDesk.Api.Models
{
    public class ConversationModels
    {
        public record ConversationRequest(string SessionId, string Message);
        public record ConversationResponse(string SessionId, string Reply, int TurnCount, string Provider);
        public record ConversationSummary(string SessionId, int TurnCount, string LastMessage);
    }
}