using DigitalWallet.Interfaces;
using MySql.Data.MySqlClient;

namespace DigitalWallet.Services;

public class AuditLogger : IAuditLogger
{
    private readonly string _connectionString;

    public AuditLogger(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    public async Task LogAsync(string action, string details)
    {
        using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        var cmd = new MySqlCommand(
            "INSERT INTO AuditLogs (Action, Details) VALUES (@action, @details)", connection);
        cmd.Parameters.AddWithValue("@action", action);
        cmd.Parameters.AddWithValue("@details", details);
        await cmd.ExecuteNonQueryAsync();
    }
}