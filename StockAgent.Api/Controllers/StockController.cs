using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StockAgent.Core.Agents;
using StockAgent.Core.Providers;

namespace StockAgent.Api.Controllers
{
    [ApiController]
    [Route("api")] // Changed to map exact python routes if possible, or we can use [Route("api/stock")] and adjust frontend
    public class StockController : ControllerBase
    {
        private readonly StockAgentCoordinator _coordinator;
        private readonly IEnumerable<IStockProvider> _providers;

        // Default tickers from python app
        private static readonly Dictionary<string, string> DEFAULT_TICKERS = new()
        {
            {"AAPL", "Apple Inc."},
            {"MSFT", "Microsoft Corp."},
            {"GOOGL", "Alphabet Inc."},
            {"AMZN", "Amazon.com Inc."},
            {"META", "Meta Platforms"},
            {"NVDA", "NVIDIA Corp."},
            {"TSLA", "Tesla Inc."}
        };

        public StockController(StockAgentCoordinator coordinator, IEnumerable<IStockProvider> providers)
        {
            _coordinator = coordinator;
            _providers = providers;
        }

        [HttpPost("analyze")]
        public async Task<IActionResult> Analyze([FromBody] AnalyzeRequest request)
        {
            var result = await _coordinator.AnalyzeStocksAsync(request.Tickers, request.Period);
            return Ok(result);
        }

        [HttpPost("analyze/data")]
        public async Task<IActionResult> AnalyzeData([FromBody] AnalyzeRequest request)
        {
            var allData = new Dictionary<string, object>();
            var errors = new List<string>();
            foreach (var ticker in request.Tickers)
            {
                foreach (var provider in _providers)
                {
                    try
                    {
                        var data = await provider.GetStockDataAsync(ticker, request.Period);
                        if (data != null && data.ContainsKey("historical_data"))
                        {
                            allData[ticker] = data;
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add(ex.ToString());
                    }
                }
            }

            if (!allData.Any()) return StatusCode(500, new { detail = "Failed to fetch data", errors = errors });
            return Ok(new { success = true, data = allData });
        }

        [HttpPost("predict")]
        public async Task<IActionResult> Predict([FromBody] PredictRequest request)
        {
            foreach (var provider in _providers)
            {
                try
                {
                    var res = await provider.GetPredictionAsync(request.Ticker, request.Days);
                    if (!res.ContainsKey("error")) return Ok(res);
                }
                catch { continue; }
            }
            return StatusCode(500, new { detail = "Prediction failed across all providers." });
        }

        [HttpPost("suggestions")]
        public async Task<IActionResult> Suggestions([FromBody] SuggestionRequest request)
        {
            foreach (var provider in _providers)
            {
                try
                {
                    var res = await provider.GetTimeframeSuggestionsAsync(request.Ticker);
                    if (res != null && res.Count > 0) return Ok(res);
                }
                catch { continue; }
            }
            return StatusCode(500, new { detail = "Suggestions failed across all providers." });
        }

        [HttpPost("chat")]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request)
        {
            var response = await _coordinator.ChatAsync(request.Message);
            return Ok(new { response = response });
        }

        [HttpGet("tickers")]
        public async Task<IActionResult> GetTickers()
        {
            var result = new Dictionary<string, object>();
            var provider = _providers.FirstOrDefault();
            
            foreach (var kvp in DEFAULT_TICKERS)
            {
                var ticker = kvp.Key;
                var name = kvp.Value;
                double price = 0.0;
                double previousClose = 0.0;
                if (provider != null)
                {
                    try
                    {
                        var data = await provider.GetStockDataAsync(ticker, "1mo");
                        if (data.TryGetValue("price", out var p))
                            price = Convert.ToDouble(p);
                        if (data.TryGetValue("previous_close", out var pc))
                            previousClose = Convert.ToDouble(pc);
                    }
                    catch { }
                }
                result[ticker] = new { name = name, price = price, previous_close = previousClose };
            }
            return Ok(result);
        }

        [HttpGet("top_gainer")]
        public async Task<IActionResult> GetTopGainer()
        {
            var provider = _providers.FirstOrDefault();
            if (provider == null) return Ok(new { success = false, error = "No provider found" });

            var gains = new Dictionary<string, double>();
            foreach (var ticker in DEFAULT_TICKERS.Keys)
            {
                try
                {
                    var data = await provider.GetStockDataAsync(ticker, "1mo");
                    if (data.TryGetValue("historical_data", out var histObj) && histObj is Dictionary<string, double> hist)
                    {
                        if (hist.Count >= 2)
                        {
                            var prices = hist.Values.ToList();
                            var o = prices[prices.Count - 2]; 
                            var c = prices[prices.Count - 1];
                            var gain = ((c - o) / o) * 100;
                            gains[ticker] = gain;
                        }
                    }
                }
                catch { }
            }

            if (gains.Any())
            {
                var topTicker = gains.OrderByDescending(g => g.Value).First().Key;
                return Ok(new { success = true, ticker = topTicker, gain = gains[topTicker] });
            }
            return Ok(new { success = false, error = "No data found" });
        }
    }

    public class AnalyzeRequest
    {
        public List<string> Tickers { get; set; } = new List<string>();
        public string Period { get; set; } = "1mo";
    }

    public class PredictRequest
    {
        public string Ticker { get; set; } = "";
        public int Days { get; set; } = 14;
    }

    public class SuggestionRequest
    {
        public string Ticker { get; set; } = "";
    }

    public class ChatRequest
    {
        public string Message { get; set; } = "";
    }
}
