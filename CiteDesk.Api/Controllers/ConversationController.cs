using Microsoft.AspNetCore.Mvc;
using CiteDesk.Api.Services;
using static CiteDesk.Api.Models.ConversationModels;
using Azure.AI.OpenAI;
using System.Text.Json;
using OpenAI.Chat;

namespace CiteDesk.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ConversationController : ControllerBase
    {
        private readonly ConversationService _conversationService;
        private readonly AzureOpenAIClient _azureOpenAIClient;
        private readonly IConfiguration _configuration;

        public ConversationController(ConversationService conversationService, AzureOpenAIClient azureAIOpenAIClient,
                IConfiguration configuration)
        {
            _azureOpenAIClient = azureAIOpenAIClient; 
            _conversationService = conversationService;
            _configuration = configuration;
        }

        [HttpPost("Chat")]
        public async Task<IActionResult> Chat([FromBody] ConversationRequest request)
        {
            var response = await _conversationService.ChatAsync(request.SessionId, request.Message);
            return Ok(response);
        }

        [HttpGet("{sessionId}")]
        public async Task<IActionResult> GetConversationSummary(string sessionId)
        {
            var summary = _conversationService.GetConversationSummary(sessionId);
            if (summary == null)
            {
                return NotFound();
            }
            return Ok(summary);
        }

        [HttpPost("stream")]
        public async Task Stream([FromBody] ConversationRequest request, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.Message) || string.IsNullOrWhiteSpace(request.SessionId))
            {
                Response.StatusCode = 400; 
                return;
            }

            Response.ContentType = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["X-Accel-Buffering"] = "no";

            var chatClient = _azureOpenAIClient.GetChatClient(_configuration["AzureOpenAI:DeploymentName"]);

            await foreach (var token in _conversationService.ChatStreamAsync(request.SessionId, request.Message, ct))
            {
                await Response.WriteAsync($"data: {JsonSerializer.Serialize(token)}\n\n");       
                await Response.Body.FlushAsync(ct);        
            }

            await Response.WriteAsync("data: [DONE]\n\n");
            await Response.Body.FlushAsync(ct);
        }

        [HttpDelete("{sessionId}")]
        public IActionResult Clear(string sessionId)
        {
            _conversationService.clearConversationHistory(sessionId);
            return NoContent();
        }
    }
}