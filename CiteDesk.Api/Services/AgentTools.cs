using OpenAI.Chat;
using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CiteDesk.Api.Services
{
    public class AgentTools
    {
        private readonly DocumentService _docs;
        public AgentTools(DocumentService docs) => _docs = docs;

        // ── 1. What the model sees: name + description + JSON schema ─────────
        public IReadOnlyList<ChatTool> Definitions { get; } = new[]
        {
            ChatTool.CreateFunctionTool(
                functionName: "list_documents",
                functionDescription: "List the PDF documents the user has uploaded (file names and page counts).",
                functionParameters: BinaryData.FromString("""{"type":"object","properties":{}}""")),

            ChatTool.CreateFunctionTool(
                functionName: "search_documents",
                functionDescription: "Search the uploaded PDF documents and return the most relevant passages with file name and page number. Use this for any question about the content of the user's documents.",
                functionParameters: BinaryData.FromString("""
                    {
                      "type": "object",
                      "properties": {
                        "query": { "type": "string", "description": "What to look for, as a short search query" },
                        "document_name": { "type": "string", "description": "Optional: part of a file name, to search only that document" }
                      },
                      "required": ["query"]
                    }
                    """)),

            ChatTool.CreateFunctionTool(
                functionName: "calculate",
                functionDescription: "Evaluate an arithmetic expression using + - * / and parentheses. Always use this for maths instead of calculating yourself.",
                functionParameters: BinaryData.FromString("""
                    {
                      "type": "object",
                      "properties": {
                        "expression": { "type": "string", "description": "For example: 6000*5+1500*5" }
                      },
                      "required": ["expression"]
                    }
                    """)),
            
            ChatTool.CreateFunctionTool(
                functionName: "getDateTime",
                functionDescription: "Get the current date and time for a country or city using its IANA time zone ID.",
                functionParameters: BinaryData.FromString("""
                    {
                    "type": "object",
                    "properties": {
                        "timezone": { 
                        "type": "string", 
                        "description": "The IANA time zone ID for the requested country or city. Examples: 'Asia/Kolkata' for India, 'Europe/London' for UK, 'Europe/Lisbon' for Portugal, 'America/New_York' for US East." 
                        },
                        "locationName": {
                        "type": "string",
                        "description": "The display name of the country or city requested by the user (e.g., 'Portugal', 'UK', 'India')."
                        }
                    },
                    "required": ["timezone", "locationName"]
                    }
                    """))

        };

        // ── 2. What runs when the model asks for a tool ──────────────────────

        public async Task<string> ExecuteAsync(string name, string argsJson, CancellationToken ct)
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(argsJson) ? "{}" : argsJson);
            var args = doc.RootElement;

            return name switch
            {
                "list_documents" => ListDocuments(),
                "search_documents" => await SearchDocumentsAsync(args, ct),
                "calculate" => Calculate(args),
                "getDateTime" => GetDateTimeByCountryName(args),
                _ => $"Unknown tool: {name}"
            };
        }
        private string ListDocuments()
        {
            var docs = _docs.GetDocuments().ToList();
            if (docs.Count == 0) return "No documents have been uploaded yet.";
            return string.Join("\n", docs.Select(d => $"- {d.FileName} ({d.Pages} pages)"));
        }
        private async Task<string> SearchDocumentsAsync(JsonElement args, CancellationToken ct)
        {
            var query = args.GetProperty("query").GetString() ?? "";
            if (query.Length > 300) return "Query too long (max 300 characters).";

            string? documentName = args.TryGetProperty("document_name", out var d) ? d.GetString() : null;
            if (documentName is { Length: > 100 }) return "Document name too long.";

            var hits = await _docs.SearchAllAsync(query, documentName, top: 5, ct: ct);
            if (hits.Count == 0) return "No matching passages found.";

            return string.Join("\n\n", hits.Select(h =>
                $"[{h.FileName}, p. {h.Page}]\n{h.Text}"));
        }
        private static string Calculate(JsonElement args)
        {
            var expression = args.GetProperty("expression").GetString() ?? "";
            if (expression.Length > 100) return "Expression too long (max 100 characters).";

            // Never trust model-written input: only digits, operators, brackets and spaces
            if (!Regex.IsMatch(expression, @"^[0-9+\-*/(). ]+$"))
                return "Only numbers and + - * / ( ) are allowed.";

            try
            {
                var result = new DataTable().Compute(expression, null);
                return $"{expression} = {result}";
            }
            catch (Exception)
            {
                return "That expression could not be calculated.";
            }
        }

        private static string GetDateTimeByCountryName(JsonElement args)
        {
            var timeZoneId = args.GetProperty("timezone").GetString()?.Trim() ?? "";
            var locationName = args.TryGetProperty("locationName", out var locProp) 
                ? locProp.GetString()?.Trim() ?? timeZoneId 
                : timeZoneId;

            // Longest valid IANA ID is ~32 chars (e.g., "America/Argentina/Buenos_Aires")
            if (string.IsNullOrEmpty(timeZoneId) || timeZoneId.Length > 40) 
                return "Invalid time zone ID length.";

            try
            {
                TimeZoneInfo targetZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
                DateTime localTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, targetZone);

                return $"Current Time in {locationName} ({targetZone.Id}): {localTime:yyyy-MM-dd HH:mm:ss}";
            }
            catch (TimeZoneNotFoundException)
            {
                return $"Time zone '{timeZoneId}' was not found. Ask the user for a specific major city in {locationName}.";
            }
        }


    }
}