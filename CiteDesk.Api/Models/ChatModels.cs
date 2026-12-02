namespace CiteDesk.Api.Models
{
   
    public record ChatRequest(string Message);
    public record ChatResponse(string Reply, string Provider)
    {
        public string V {get;}
    }
    
}