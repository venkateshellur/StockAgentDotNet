using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StockAgent.Core.Providers;
using VenEl.DynamicAgents.Core.Interfaces;
using VenEl.DynamicAgents.Core.Models;
using StockAgent.Core.Tools;

namespace StockAgent.Core.Agents
{
    public class StockAgentCoordinator
    {
        private readonly IEnumerable<IStockProvider> _providers;
        private readonly IAgentFactory _agentFactory;
        private readonly ILlmClientFactory _llmClientFactory;
        private readonly IAgentLogger _logger;
        private readonly IToolRegistry _toolRegistry;
        
        public StockAgentCoordinator(
            IEnumerable<IStockProvider> providers, 
            IAgentFactory agentFactory,
            ILlmClientFactory llmClientFactory,
            IAgentLogger logger,
            IToolRegistry toolRegistry)
        {
            _providers = providers;
            _agentFactory = agentFactory;
            _llmClientFactory = llmClientFactory;
            _logger = logger;
            _toolRegistry = toolRegistry;
        }

        public async Task<Dictionary<string, object>> AnalyzeStocksAsync(List<string> tickers, string period = "1mo")
        {
            var allData = new Dictionary<string, object>();
            foreach (var provider in _providers)
            {
                foreach(var ticker in tickers)
                {
                    try 
                    {
                        var data = await provider.GetStockDataAsync(ticker, period);
                        allData[ticker] = data;
                    }
                    catch 
                    {
                        // Fallback to next provider
                    }
                }
                
                if (allData.Count > 0) break;
            }

            var agentConfig = new AgentConfig
            {
                Id = "stock_agent_01",
                Name = "Intelligent Stock Agent",
                Type = "ReAct",
                Provider = "OpenAI",
                Model = Environment.GetEnvironmentVariable("OpenAI__Model") ?? "gpt-4o",
                Persona = "You are an intelligent financial AI agent. Your job is to analyze the historical stock trends for the requested tickers. You MUST return your response in Markdown, including a section titled '## Highlights'.",
                Tools = new List<string> { "get_stock_data" }
            };

            string analysisResult = string.Empty;
            var llmClient = _llmClientFactory.GetClient(agentConfig);
            var tools = _toolRegistry.GetTools(agentConfig.Tools);
            var agent = _agentFactory.CreateAgent(agentConfig, llmClient, _logger, tools);
            
            string prompt = $"Please analyze the following stock tickers: {string.Join(", ", tickers)} for a period of {period}.";
            try
            {
                analysisResult = await agent.ExecuteAsync(prompt);
            }
            catch (Exception ex)
            {
                analysisResult = "Analysis unavailable. Please ensure OpenAI__ApiKey is set in the environment variables. Error: " + ex.Message;
            }

            return new Dictionary<string, object>
            {
                { "success", true },
                { "data", allData },
                { "analysis", analysisResult }
            };
        }

        public async Task<string> ChatAsync(string message)
        {
            var agentConfig = new AgentConfig
            {
                Id = "stock_agent_01",
                Name = "Intelligent Stock Agent",
                Type = "GenerativeUI",
                Provider = "OpenAI",
                Model = Environment.GetEnvironmentVariable("OpenAI__Model") ?? "gpt-4o",
                Persona = "You are a helpful AI financial assistant. Answer the user's questions about stocks and markets. Provide visual, HTML-based widgets when appropriate. Use the provided context data to answer questions accurately without using placeholders.",
                Tools = new List<string>()
            };

            // Inject data into the prompt since the client doesn't natively execute tools
            var contextData = "";
            var provider = _providers.FirstOrDefault();
            if (provider != null)
            {
                var possibleTickers = new[] { "AAPL", "MSFT", "GOOGL", "AMZN", "META", "NVDA", "TSLA" };
                foreach (var t in possibleTickers)
                {
                    if (message.Contains(t, StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            var data = await provider.GetStockDataAsync(t, "1d");
                            if (data.TryGetValue("price", out var price))
                            {
                                contextData += $"\nCurrent {t} Data: Price=${price}";
                                if (data.TryGetValue("previous_close", out var prev))
                                {
                                    var p = Convert.ToDouble(price);
                                    var c = Convert.ToDouble(prev);
                                    var change = ((p - c) / c) * 100;
                                    contextData += $", Change={change:F2}%";
                                }
                            }
                        }
                        catch { }
                    }
                }
            }

            var enrichedMessage = message;
            if (!string.IsNullOrEmpty(contextData))
            {
                enrichedMessage += "\n\n[System Context Data:]" + contextData;
            }

            var llmClient = _llmClientFactory.GetClient(agentConfig);
            var tools = _toolRegistry.GetTools(agentConfig.Tools);
            var agent = _agentFactory.CreateAgent(agentConfig, llmClient, _logger, tools);
            
            try
            {
                return await agent.ExecuteAsync(enrichedMessage);
            }
            catch (Exception ex)
            {
                return "Chat unavailable. Please ensure OpenAI__ApiKey is set in the environment variables. Error: " + ex.Message;
            }
        }
    }
}
