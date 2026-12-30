
namespace Celd.Server.Data;

public sealed class LoginAttempt
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public int FailedAttempts { get; set; }

    public DateTime? LockedUntilUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
