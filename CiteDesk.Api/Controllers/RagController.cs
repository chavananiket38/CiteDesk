 using Microsoft.AspNetCore.Mvc;
 using static CiteDesk.Api.Models.RagModels;
 using CiteDesk.Api.Services;

 namespace CiteDesk.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RagController : ControllerBase
    {
        private readonly RagService _ragService;

        public RagController(RagService ragService)
        {
            _ragService = ragService;
        }

        [HttpPost("ingest")]
        public async Task<IActionResult> IngestDocument([FromBody] IngestRequest request)
        {
            try
            {
                int ingestedCount = await _ragService.IngestDocumentAsync(request.DocumentName, request.Content);
                return Ok(new { Message = $"Document '{request.DocumentName}' ingested successfully.", IngestedCount = ingestedCount });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"Error ingesting document: {ex.Message}" });
            }
        }

        [HttpPost("ask")]
        public async Task<IActionResult> AskQuestion([FromBody] AskRequest request)
        {
            try
            {
                var(answer, sources) = await _ragService.AskAsync(request.Question);
                return Ok(new AskResponse(answer, sources));
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"Error processing question: {ex.Message}" });
            }
        }
    }
}