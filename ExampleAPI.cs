using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Npgsql;

namespace My.Functions;

public class Coin
{
    public string id { get; set; } = "";
    public string name { get; set; } = "";
    public string symbol { get; set; } = "";
    public string image { get; set; } = "";
    public decimal current_price { get; set; }
    public decimal price_change_percentage_24h { get; set; }
    public long market_cap { get; set; }
}

public class CryptoAPI
{
    private readonly ILogger<CryptoAPI> _logger;
    private readonly string _connectionString;

    public CryptoAPI(ILogger<CryptoAPI> logger)
    {
        _logger = logger;
        _connectionString = Environment.GetEnvironmentVariable("PostgreSQLConnection") 
            ?? throw new InvalidOperationException("PostgreSQLConnection is not set");
    }

 [Function("GetCoinById")]
    public async Task<IActionResult> GetCoinById([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "coins/{coinId}")] HttpRequest req, string coinId)
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            var command = new NpgsqlCommand(@"
                SELECT id, name, symbol, image, current_price, price_change_percentage_24h, market_cap
                FROM coins 
                WHERE id = @coinId", 
                connection);
            
            command.Parameters.AddWithValue("@coinId", coinId);

            var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var coin = new Coin
                {
                    id = reader.GetString(0),
                    name = reader.GetString(1),
                    symbol = reader.GetString(2),
                    image = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    current_price = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),
                    price_change_percentage_24h = reader.IsDBNull(5) ? 0 : reader.GetDecimal(5),
                    market_cap = reader.IsDBNull(6) ? 0 : reader.GetInt64(6)
                };

                _logger.LogInformation("Retrieved coin: {CoinId}", coinId);
                return new OkObjectResult(coin);
            }

            _logger.LogWarning("Coin not found: {CoinId}", coinId);
            return new NotFoundObjectResult(new { message = "Coin not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting coin {CoinId}", coinId);
            return new StatusCodeResult(500);
        }
    }
}