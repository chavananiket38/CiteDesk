using Azure.AI.OpenAI;
using System.Threading.RateLimiting;
using Microsoft.SemanticKernel;
using Microsoft.AspNetCore.HttpOverrides;
using OpenAI;
using Scalar.AspNetCore;
using CiteDesk.Api.Plugins;
using CiteDesk.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                  ?? ["http://localhost:5173"];
builder.Services.AddCors(options =>
{
   options.AddPolicy("ReactApp", policy => 
        policy.WithOrigins(corsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddSingleton( sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    return new AzureOpenAIClient(
        new Uri(config["AzureOpenAI:Endpoint"]!),
        new Azure.AzureKeyCredential(config["AzureOpenAI:ApiKey"]!)
    );
});

builder.Services.AddSingleton<OpenAIClient>( sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    return new OpenAIClient(config["OpenAI:ApiKey"]!
    );
});

builder.Services.AddSingleton<RagService>(); 
builder.Services.AddSingleton<ConversationService>();
builder.Services.AddSingleton<QdrantVectorService>();
builder.Services.AddSingleton<DocumentService>();
builder.Services.AddSingleton<AgentTools>();
builder.Services.AddSingleton<AgentService>();

builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var kb = Kernel.CreateBuilder();
    kb.AddAzureOpenAIChatCompletion(
        deploymentName: config["AzureOpenAI:DeploymentName"]!,
        endpoint: config["AzureOpenAI:Endpoint"]!,
        apiKey: config["AzureOpenAI:ApiKey"]!
    );
    var kernel = kb.Build();
    kernel.Plugins.AddFromType<DevToolsPlugin>();
    kernel.Plugins.AddFromType<ProjectPlugin>();
    return kernel;
});

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("agent", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();
app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseCors("ReactApp");
app.UseRateLimiter();
app.UseStaticFiles();

app.MapControllers(); 
app.MapGet("/health", () => Results.Ok(new {status = "ok", time = DateTime.UtcNow}));

app.Run();

