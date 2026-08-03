using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YahooFinanceApi;
using Skender.Stock.Indicators;
using MathNet.Numerics;

namespace StockAgent.Core.Providers
{
    public class YFinanceProvider : IStockProvider
    {
        public async Task<Dictionary<string, object>> GetStockDataAsync(string ticker, string period = "1mo")
        {
            var today = DateTime.Today;
            var startDate = today.AddMonths(-1);
            if (period == "3mo") startDate = today.AddMonths(-3);
            if (period == "1y") startDate = today.AddYears(-1);
            if (period == "max") startDate = today.AddYears(-10);

            var history = await Yahoo.GetHistoricalAsync(ticker, startDate, today, Period.Daily);
            
            if (!history.Any())
                throw new Exception($"No data found for {ticker}");

            var quotes = history.Select(h => new Quote
            {
                Date = h.DateTime,
                Open = h.Open,
                High = h.High,
                Low = h.Low,
                Close = h.Close,
                Volume = h.Volume
            }).ToList();

            var historicalData = new Dictionary<string, double>();
            foreach (var candle in history)
            {
                historicalData[candle.DateTime.ToString("yyyy-MM-dd")] = (double)candle.Close;
            }

            var sma20 = quotes.GetSma(20).Select(x => x.Sma).ToList();
            var sma50 = quotes.GetSma(50).Select(x => x.Sma).ToList();
            var macd = quotes.GetMacd().Select(x => x.Macd).ToList();
            var macdSignal = quotes.GetMacd().Select(x => x.Signal).ToList();
            var rsi = quotes.GetRsi(14).Select(x => x.Rsi).ToList();

            var result = new Dictionary<string, object>
            {
                { "provider", "YFinance" },
                { "name", ticker },
                { "price", (double)quotes.Last().Close },
                { "previous_close", quotes.Count > 1 ? (double)quotes[quotes.Count - 2].Close : (double?)null },
                { "historical_data", historicalData },
                { "sma20_data", sma20 },
                { "sma50_data", sma50 },
                { "macd_line", macd },
                { "macd_signal", macdSignal },
                { "rsi_data", rsi },
                { "recent_news", new List<object>() },
                { "requested_period", period },
                { "actual_period", $"{history.Count} trading days" }
            };
            
            return result;
        }

        public Task<List<Dictionary<string, object>>> GetMacroNewsAsync()
        {
            return Task.FromResult(new List<Dictionary<string, object>>());
        }

        public async Task<Dictionary<string, object>> GetPredictionAsync(string ticker, int days)
        {
            var today = DateTime.Today;
            var history = await Yahoo.GetHistoricalAsync(ticker, today.AddMonths(-6), today, Period.Daily);
            if (!history.Any())
                return new Dictionary<string, object> { { "error", "No historical data for prediction." } };

            var prices = history.Select(h => (double)h.Close).ToArray();
            var x = Enumerable.Range(0, prices.Length).Select(i => (double)i).ToArray();

            // 2nd degree polynomial: y = c + bx + ax^2
            double[] p = Fit.Polynomial(x, prices, 2);

            var lastDate = history.Last().DateTime.Date;
            var futureDates = new List<string>();
            var futurePrices = new List<double>();

            for (int i = 1; i <= days; i++)
            {
                var nextDate = lastDate.AddDays(i);
                if (nextDate.DayOfWeek == DayOfWeek.Saturday) nextDate = nextDate.AddDays(2);
                if (nextDate.DayOfWeek == DayOfWeek.Sunday) nextDate = nextDate.AddDays(1);
                
                lastDate = nextDate;
                var futureX = prices.Length + i - 1;
                // p[0] + p[1]*x + p[2]*x^2
                var predY = p[0] + (p[1] * futureX) + (p[2] * Math.Pow(futureX, 2));
                
                futureDates.Add(nextDate.ToString("yyyy-MM-dd"));
                futurePrices.Add(predY);
            }

            return new Dictionary<string, object>
            {
                { "dates", futureDates },
                { "prices", futurePrices }
            };
        }

        public async Task<Dictionary<string, string>> GetTimeframeSuggestionsAsync(string ticker)
        {
            var history = await Yahoo.GetHistoricalAsync(ticker, DateTime.Today.AddYears(-5), DateTime.Today, Period.Daily);
            if (!history.Any()) return new Dictionary<string, string>();

            var prices = history.Select(h => (double)h.Close).ToArray();

            string CalcSignal(int daysLookback)
            {
                if (prices.Length < daysLookback) return "N/A";
                var slice = prices.Skip(prices.Length - daysLookback).ToArray();
                var currentPrice = slice.Last();
                var startPrice = slice.First();
                
                var pctChange = ((currentPrice - startPrice) / startPrice) * 100;
                
                if (pctChange > 5) return "BUY";
                if (pctChange < -5) return "SELL";
                return "HOLD";
            }

            return new Dictionary<string, string>
            {
                { "1 Month", CalcSignal(21) },
                { "3 Months", CalcSignal(63) },
                { "6 Months", CalcSignal(126) },
                { "1 Year", CalcSignal(252) },
                { "5 Years", CalcSignal(1260) },
                { "Max", CalcSignal(prices.Length) }
            };
        }
    }
}
