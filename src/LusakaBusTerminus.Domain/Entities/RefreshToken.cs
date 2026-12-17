using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.Entities;

public class RefreshToken : BaseEntity
{
    private RefreshToken() { }

    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;
    public string Token { get; private set; } = null!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? ReplacedByToken { get; private set; }
    public string? ReasonRevoked { get; private set; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsActive => RevokedAt == null && !IsExpired;

    internal static RefreshToken Create(Guid userId, string token, DateTime expiresAt)
    {
        Guard.Against(expiresAt <= DateTime.UtcNow, "Refresh token expiry must be in the future.");
        return new RefreshToken
        {
            UserId = Guard.NotEmptyGuid(userId, "User"),
            Token = Guard.NotEmpty(token, "Token", 500),
            ExpiresAt = expiresAt
        };
    }

    public void Revoke(string reason, string? replacedByToken = null)
    {
        if (RevokedAt != null) return; // already revoked
        RevokedAt = DateTime.UtcNow;
        ReasonRevoked = Guard.NotEmpty(reason, "Reason", 200);
        ReplacedByToken = replacedByToken;
    }
}
