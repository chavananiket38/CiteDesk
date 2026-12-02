using Azure.AI.OpenAI;
using Microsoft.AspNetCore.Components.Web;
using OpenAI.Chat;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text;
using static CiteDesk.Api.Models.ConversationModels;

namespace CiteDesk.Api.Services
{
    public class ConversationService
    {
        private readonly AzureOpenAIClient _azureOpenAIClient;
        private readonly IConfiguration _configuration;

        private readonly ConcurrentDictionary<string, List<OpenAI.Chat.ChatMessage>> conversationHistories = new();
        public ConversationService(AzureOpenAIClient azureOpenAIClient, IConfiguration configuration)
        {
            _azureOpenAIClient = azureOpenAIClient;
            _configuration = configuration;
        }

        public async Task<ConversationResponse> ChatAsync(string sessionId, string userMessage)
        {
            // Get or create the conversation history for the session
            var conversationHistory = conversationHistories.GetOrAdd(sessionId, _ => new List<OpenAI.Chat.ChatMessage>{
            new SystemChatMessage(
                 "You are a helpful .NET developer assistant. " +
                 "Remember everything said in this conversation.")
            });

            // Add the user's message to the conversation history
            conversationHistory.Add(userMessage);

            // Create a chat request with the conversation history
            var chatClient = _azureOpenAIClient.GetChatClient(
                _configuration["AzureOpenAI:DeploymentName"]!);
            var result = await chatClient.CompleteChatAsync(conversationHistory);
            var reply = result.Value.Content[0].Text;

            // Add AI reply to history for next turn
            conversationHistory.Add(new AssistantChatMessage(reply));

            return new ConversationResponse(
                sessionId, reply,
                TurnCount: (conversationHistory.Count - 1) / 2,
                Provider: "Azure OpenAI");
        }

        public bool clearConversationHistory(string sessionId)
        {
            return conversationHistories.TryRemove(sessionId, out _);
        }

        public ConversationSummary GetConversationSummary(string sessionId)
        {
            if (conversationHistories.TryGetValue(sessionId, out var conversationHistory))
            {
                var lastMessage = conversationHistory.OfType<UserChatMessage>().LastOrDefault()?.Content.FirstOrDefault()?.Text ?? string.Empty;
                var turnCount = (conversationHistory.Count - 1) / 2; // Each turn consists of a user message and an AI reply
                return new ConversationSummary(sessionId, turnCount, lastMessage);
            }
            else
            {
                return new ConversationSummary(sessionId, 0, string.Empty);
            }
            
        }

        public async IAsyncEnumerable<string> ChatStreamAsync(string sessionId, string userMessage, [EnumeratorCancellation] CancellationToken ct = default)
        {
            var conversationHistory = conversationHistories.GetOrAdd(sessionId, _ => new List<OpenAI.Chat.ChatMessage>
            {
               new SystemChatMessage(
                "You are a helpful .Net developer assistant. " +
                "Remember everything said in this conversation. "
               ) 
            });

            conversationHistory.Add(new UserChatMessage(userMessage));
            var chatClient = _azureOpenAIClient.GetChatClient(
                _configuration["AzureOpenAI:DeploymentName"!]
            );

            var fullReply = new StringBuilder();

            try
            {
                await foreach (var update in chatClient.CompleteChatStreamingAsync(
                    conversationHistory, cancellationToken: ct
                ))
                {
                    foreach(var part in update.ContentUpdate)
                    {
                        if (!string.IsNullOrEmpty(part.Text))
                        {
                            fullReply.Append(part.Text);
                            yield return part.Text;
                        }
                    }
                }
            }
            finally
            {
                if(fullReply.Length > 0)
                    conversationHistory.Add(new AssistantChatMessage(fullReply.ToString())); 
            }
        }
    }   
}
