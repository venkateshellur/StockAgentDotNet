using System.Collections.Generic;
using System.Threading.Tasks;

namespace StockAgent.Core.Providers
{
    public interface IStockProvider
    {
        Task<Dictionary<string, object>> GetStockDataAsync(string ticker, string period = "1mo");
        Task<List<Dictionary<string, object>>> GetMacroNewsAsync();
        Task<Dictionary<string, object>> GetPredictionAsync(string ticker, int days);
        Task<Dictionary<string, string>> GetTimeframeSuggestionsAsync(string ticker);
    }
}
