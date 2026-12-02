using Microsoft.AspNetCore.Mvc;
using Azure.AI.OpenAI;
using OpenAI.Chat;
using CiteDesk.Api.Models;
using OpenAI;

namespace CiteDesk.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly AzureOpenAIClient _azureClient;
        private readonly OpenAIClient _openAIClient;
        private readonly IConfiguration _configuration;

        public ChatController(AzureOpenAIClient azureClient, OpenAIClient openAIClient, IConfiguration configuration)
        {
            _azureClient = azureClient;
            _openAIClient = openAIClient;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<ActionResult<ChatResponse>> Post(
            [FromBody] ChatRequest request, [FromQuery] string provider = "azure")
        {
            if(string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest("Message cannot be empty.");
            }

            (ChatClient chatClient, string providerName) = provider.ToLower() switch
            {
                "openai" => (_openAIClient.GetChatClient(_configuration["OpenAI:DeploymentName"]), "OpenAI Direct"),
                _ => (_azureClient.GetChatClient(_configuration["AzureOpenAI:DeploymentName"]), "Azure OpenAI")
            
            };
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a helpful .net AI assistant."),
                new UserChatMessage(request.Message)
            };

            var result = await chatClient.CompleteChatAsync(messages);
            return Ok(new ChatResponse(result.Value.Content[0].Text, "Azure OpenAI"));
        }
        
    }
}   