using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace StockAgent.Core.Providers
{
    public class MockStockProvider : IStockProvider
    {
        public Task<Dictionary<string, object>> GetStockDataAsync(string ticker, string period = "1mo")
        {
            var random = new Random();
            var basePrice = 150.0;
            var currentPrice = basePrice + (random.NextDouble() * 20 - 10);
            
            var historicalData = new Dictionary<string, double>();
            var sma20Data = new List<double?>();
            var sma50Data = new List<double?>();
            var macdLine = new List<double?>();
            var macdSignal = new List<double?>();
            var rsiData = new List<double?>();
            
            var today = DateTime.Today;
            int days = 100;
            
            for (int i = days; i >= 0; i--)
            {
                var dateStr = today.AddDays(-i).ToString("yyyy-MM-dd");
                var price = currentPrice + (Math.Sin(i * 0.1) * 10) + (random.NextDouble() * 5);
                historicalData[dateStr] = price;
                sma20Data.Add(price * 0.98);
                sma50Data.Add(price * 0.95);
                macdLine.Add(Math.Cos(i * 0.1) * 2);
                macdSignal.Add(Math.Cos(i * 0.1) * 1.5);
                rsiData.Add(50 + (Math.Sin(i * 0.1) * 20));
            }
            
            var result = new Dictionary<string, object>
            {
                { "provider", "MockData" },
                { "name", $"{ticker} (Mock Corp)" },
                { "price", currentPrice },
                { "previous_close", basePrice },
                { "historical_data", historicalData },
                { "sma20_data", sma20Data },
                { "sma50_data", sma50Data },
                { "macd_line", macdLine },
                { "macd_signal", macdSignal },
                { "rsi_data", rsiData },
                { "recent_news", new List<object>
                    {
                        new {
                            title = $"{ticker} sees strong mock quarterly performance",
                            summary = $"Analysts are bullish on {ticker}'s latest mock earnings report. The company has shown resilience in the simulated market environment.",
                            publisher = "Mock Financial News",
                            pubDate = DateTime.Now.AddHours(-2).ToString("O"),
                            url = "#"
                        },
                        new {
                            title = $"New product lineup from {ticker} leaked",
                            summary = $"Rumors suggest {ticker} is preparing to announce a major simulated product upgrade next month.",
                            publisher = "Mock Tech Insider",
                            pubDate = DateTime.Now.AddHours(-5).ToString("O"),
                            url = "#"
                        }
                    }
                },
                { "actual_period", $"{days} days" },
                { "warning", $"Mock provider used because Yahoo Finance requires auth." }
            };
            
            return Task.FromResult(result);
        }

        public Task<List<Dictionary<string, object>>> GetMacroNewsAsync()
        {
            var news = new List<Dictionary<string, object>>
            {
                new Dictionary<string, object>
                {
                    { "title", "Mock Macro News: Global Markets Rally" },
                    { "summary", "This is a mock summary of global events." }
                }
            };
            return Task.FromResult(news);
        }

        public Task<Dictionary<string, object>> GetPredictionAsync(string ticker, int days)
        {
            var dates = new List<string>();
            var prices = new List<double>();
            var today = DateTime.Today;
            var lastPrice = 150.0;
            var random = new Random();
            
            for (int i = 1; i <= days; i++)
            {
                dates.Add(today.AddDays(i).ToString("yyyy-MM-dd"));
                prices.Add(lastPrice + (i * 0.5) + (random.NextDouble() * 2 - 1));
            }
            
            return Task.FromResult(new Dictionary<string, object>
            {
                { "dates", dates },
                { "prices", prices }
            });
        }

        public Task<Dictionary<string, string>> GetTimeframeSuggestionsAsync(string ticker)
        {
            return Task.FromResult(new Dictionary<string, string>
            {
                { "1 Month", "BUY" },
                { "3 Months", "HOLD" },
                { "6 Months", "BUY" },
                { "1 Year", "SELL" },
                { "5 Years", "BUY" },
                { "Max", "HOLD" }
            });
        }
    }
}
