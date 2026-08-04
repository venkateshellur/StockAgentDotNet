using StockAgent.Core.Agents;
using StockAgent.Core.Providers;
using VenEl.DynamicAgents.Core.Interfaces;
using VenEl.DynamicAgents.Core.Engine;
using VenEl.DynamicAgents.Core.Loggers;
using VenEl.DynamicAgents.Infrastructure.Factories;
using StockAgent.Core.Tools;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder => builder.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader());
});

// Configure our core services
builder.Services.AddScoped<IStockProvider, MockStockProvider>();
builder.Services.AddScoped<StockAgentCoordinator>();

// Register VenEl.DynamicAgents core services and tools
builder.Services.AddScoped<IToolRegistry, DefaultToolRegistry>();
builder.Services.AddScoped<IAgentFactory>(sp => 
{
    var factory = new DefaultAgentFactory();
    factory.RegisterAgentType("ReAct", (config, client, logger, tools) => 
        new VenEl.DynamicAgents.Core.Agents.ConfiguredAgent(config, client, logger, tools));
    factory.RegisterAgentType("GenerativeUI", (config, client, logger, tools) => 
        new VenEl.DynamicAgents.GenerativeUI.GenerativeUIAgent(config, client, logger, tools));
    return factory;
});
builder.Services.AddScoped<IAgentLogger, ConsoleAgentLogger>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<ILlmClientFactory>(sp => 
{
    var factory = new LlmClientFactory();
    var config = sp.GetRequiredService<IConfiguration>();
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient("OpenAI");
    
    var apiKey = config["OpenAI:ApiKey"] ?? string.Empty;
    var baseUrl = config["OpenAI:BaseUrl"] ?? "https://api.openai.com/v1";
    
    var openAiClient = new VenEl.DynamicAgents.Infrastructure.Clients.OpenAiCompatibleClient(httpClient, apiKey, baseUrl);
    factory.RegisterProvider("OpenAI", openAiClient);
    
    return factory;
});
builder.Services.AddScoped<ITool, StockDataTool>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();
