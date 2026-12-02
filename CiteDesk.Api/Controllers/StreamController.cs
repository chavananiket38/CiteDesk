using Microsoft.AspNetCore.Mvc;
using Azure.AI.OpenAI;
using CiteDesk.Api.Models;
using OpenAI.Chat;
using System.Text.Json;

namespace CiteDesk.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StreamController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly AzureOpenAIClient _azureOpenAIClient;

        public StreamController(IConfiguration configuration, AzureOpenAIClient azureOpenAIClient)
        {
            _configuration = configuration;
            _azureOpenAIClient = azureOpenAIClient;
        }

        [HttpPost("chat")]
        public async Task StreamChat([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
            {
                Response.StatusCode = 400; 
                return;
            }

            Response.ContentType = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["X-Accel-Buffering"] = "no";

            var chatClient = _azureOpenAIClient.GetChatClient(_configuration["AzureOpenAI:DeploymentName"]);

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a helpful .net AI assistant."),
                new UserChatMessage(request.Message)
            };

            await foreach (var update in chatClient.CompleteChatStreamingAsync(messages))
            {
                foreach(var part in update.ContentUpdate)
                {
                    if (!string.IsNullOrEmpty(part.Text))
                    {
                        var json = JsonSerializer.Serialize(new { text = part.Text });
                        await Response.WriteAsync($"data: {json}\n\n");

                        await Response.Body.FlushAsync();
                    }
                }
            }

            await Response.WriteAsync("data: [DONE]\n\n");
            await Response.Body.FlushAsync();
        }
    }
}