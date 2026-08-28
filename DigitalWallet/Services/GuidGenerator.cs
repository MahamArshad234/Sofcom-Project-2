using DigitalWallet.Interfaces;

namespace DigitalWallet.Services;

public class GuidGenerator : IGuidGenerator
{
    public Guid InstanceId { get; } = Guid.NewGuid();
}