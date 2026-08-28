using DigitalWallet.Exceptions;
using DigitalWallet.Interfaces;
using DigitalWallet.Models;
using MySql.Data.MySqlClient;

namespace DigitalWallet.Repositories;

public class WalletRepository : IWalletRepository
{
    private readonly string _connectionString;

    public WalletRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();
        var cmd = new MySqlCommand("SELECT UserId, Username, Email, PasswordHash, Role FROM Users WHERE Username = @username", conn);
        cmd.Parameters.AddWithValue("@username", username);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new User
            {
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                Username = reader.GetString(reader.GetOrdinal("Username")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
                Role = reader.GetString(reader.GetOrdinal("Role"))
            };
        }
        return null;
    }

    public async Task<int> CreateUserAndWalletAsync(User user)
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();
        using var transaction = await conn.BeginTransactionAsync();

        try
        {
            var userCmd = new MySqlCommand(
                "INSERT INTO Users (Username, Email, PasswordHash, Role) VALUES (@u, @e, @p, @r); SELECT LAST_INSERT_ID();",
                conn, transaction);
            userCmd.Parameters.AddWithValue("@u", user.Username);
            userCmd.Parameters.AddWithValue("@e", user.Email);
            userCmd.Parameters.AddWithValue("@p", user.PasswordHash);
            userCmd.Parameters.AddWithValue("@r", user.Role);

            int userId = Convert.ToInt32(await userCmd.ExecuteScalarAsync());

            // Naye user ke banne par automatically $1000 balance ka wallet allocate ho jayega
            var walletCmd = new MySqlCommand(
                "INSERT INTO Wallets (UserId, Balance) VALUES (@userId, 1000.0000)",
                conn, transaction);
            walletCmd.Parameters.AddWithValue("@userId", userId);
            await walletCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
            return userId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<Wallet?> GetWalletByUserIdAsync(int userId)
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();
        var cmd = new MySqlCommand("SELECT WalletId, UserId, Balance, Currency FROM Wallets WHERE UserId = @userId", conn);
        cmd.Parameters.AddWithValue("@userId", userId);

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new Wallet
            {
                WalletId = reader.GetInt32(reader.GetOrdinal("WalletId")),
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                Balance = reader.GetDecimal(reader.GetOrdinal("Balance")),
                Currency = reader.GetString(reader.GetOrdinal("Currency"))
            };
        }
        return null;
    }

    public async Task ExecuteTransferAsync(int senderWalletId, int receiverWalletId, decimal amount)
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            // Balance check karein
            var checkCmd = new MySqlCommand("SELECT Balance FROM Wallets WHERE WalletId = @sId FOR UPDATE", conn, tx);
            checkCmd.Parameters.AddWithValue("@sId", senderWalletId);
            var balanceObj = await checkCmd.ExecuteScalarAsync();

            if (balanceObj == null)
                throw new NotFoundException("Sender wallet not found.");

            decimal balance = Convert.ToDecimal(balanceObj);

            if (balance < amount)
            {
                throw new InsufficientBalanceException("Insufficient wallet balance for transfer.");
            }

            // Sender ke account se deduct karein
            var deductCmd = new MySqlCommand("UPDATE Wallets SET Balance = Balance - @amt WHERE WalletId = @sId", conn, tx);
            deductCmd.Parameters.AddWithValue("@amt", amount);
            deductCmd.Parameters.AddWithValue("@sId", senderWalletId);
            await deductCmd.ExecuteNonQueryAsync();

            // Receiver ke account mein add karein
            var creditCmd = new MySqlCommand("UPDATE Wallets SET Balance = Balance + @amt WHERE WalletId = @rId", conn, tx);
            creditCmd.Parameters.AddWithValue("@amt", amount);
            creditCmd.Parameters.AddWithValue("@rId", receiverWalletId);
            int rowsAffected = await creditCmd.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
                throw new NotFoundException("Receiver wallet does not exist.");

            // Transactions Table mein record log karein
            var logCmd = new MySqlCommand(
                "INSERT INTO Transactions (SenderWalletId, ReceiverWalletId, Amount, TransactionType) VALUES (@sId, @rId, @amt, 'Transfer')",
                conn, tx);
            logCmd.Parameters.AddWithValue("@sId", senderWalletId);
            logCmd.Parameters.AddWithValue("@rId", receiverWalletId);
            logCmd.Parameters.AddWithValue("@amt", amount);
            await logCmd.ExecuteNonQueryAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}