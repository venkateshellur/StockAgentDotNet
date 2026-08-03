#r "bin/Debug/net10.0/StockAgent.Core.dll"
#r "bin/Debug/net10.0/YahooFinanceApi.dll"
#r "bin/Debug/net10.0/Skender.Stock.Indicators.dll"
using StockAgent.Core.Providers;
var provider = new YFinanceProvider();
try {
    var data = await provider.GetStockDataAsync("AAPL", "1mo");
    Console.WriteLine("Success: " + data["price"]);
} catch (Exception e) {
    Console.WriteLine("Error: " + e.Message);
}
