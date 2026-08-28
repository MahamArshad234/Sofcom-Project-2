using DigitalWallet.Models;

namespace DigitalWallet.Interfaces;

public interface IWalletRepository
{
    Task<User?> GetUserByUsernameAsync(string username);
    Task<int> CreateUserAndWalletAsync(User user);
    Task<Wallet?> GetWalletByUserIdAsync(int userId);
    Task ExecuteTransferAsync(int senderWalletId, int receiverWalletId, decimal amount);
}