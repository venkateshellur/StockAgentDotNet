using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using StockAgent.Core.Providers;
using VenEl.DynamicAgents.Core.Interfaces;

namespace StockAgent.Core.Tools
{
    public class StockDataTool : ITool
    {
        private readonly IEnumerable<IStockProvider> _providers;

        public StockDataTool(IEnumerable<IStockProvider> providers)
        {
            _providers = providers;
        }

        public string Name => "get_stock_data";

        public string Description => "Fetches historical price data and metadata for a given stock ticker over a specific period.";

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                ticker = new { type = "string", description = "The stock ticker symbol (e.g. AAPL)" },
                period = new { type = "string", description = "The historical period (e.g. '1mo', '3mo', '1y')" }
            },
            required = new[] { "ticker", "period" }
        };

        public async Task<string> ExecuteAsync(string argumentsJson)
        {
            try
            {
                var args = JsonSerializer.Deserialize<Dictionary<string, string>>(argumentsJson);
                if (args == null || !args.TryGetValue("ticker", out var ticker) || !args.TryGetValue("period", out var period))
                {
                    return "Error: Missing required arguments 'ticker' and/or 'period'.";
                }

                foreach (var provider in _providers)
                {
                    try
                    {
                        var data = await provider.GetStockDataAsync(ticker, period);
                        return JsonSerializer.Serialize(data);
                    }
                    catch
                    {
                        // Fallback to the next provider
                    }
                }

                return $"Error: Could not retrieve data for ticker {ticker}.";
            }
            catch (Exception ex)
            {
                return $"Error executing tool: {ex.Message}";
            }
        }
    }
}
