namespace DigitalWallet.Interfaces;

public interface IAuditLogger
{
    Task LogAsync(string action, string details);
}