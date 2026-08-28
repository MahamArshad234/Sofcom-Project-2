namespace DigitalWallet.Models;

public class Transaction
{
    public int TransactionId { get; set; }
    public int? SenderWalletId { get; set; }
    public int? ReceiverWalletId { get; set; }
    public decimal Amount { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public string Status { get; set; } = "Completed";
    public DateTime CreatedAt { get; set; }
}