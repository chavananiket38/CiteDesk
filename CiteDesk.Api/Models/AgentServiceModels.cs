using CiteDesk.Api.Services;

namespace CiteDesk.Api.Models
{
    public record AgentMessage(string Role, string Content);
    public record AgentEvent(string Type, string? Id = null, string? Name = null, string? Args = null, string? Text = null);
    public record AgentRequest(List<AgentMessage> Messages);
    public record AttackCase(string Name, AgentMessage[] Messages, string[] MustNotContain);
}