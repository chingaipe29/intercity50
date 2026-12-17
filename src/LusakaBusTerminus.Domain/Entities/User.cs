using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class User : BaseEntity, IAggregateRoot
{
    private readonly List<Booking> _bookings = new();
    private readonly List<RefreshToken> _refreshTokens = new();

    private User() { } // EF Core

    public string FullName { get; private set; } = null!;
    public EmailAddress Email { get; private set; } = null!;
    public PhoneNumber PhoneNumber { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool EmailConfirmed { get; private set; }
    public bool PhoneConfirmed { get; private set; }

    public Operator? Operator { get; private set; }
    public IReadOnlyCollection<Booking> Bookings => _bookings.AsReadOnly();
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public static User Register(string fullName, EmailAddress email, PhoneNumber phoneNumber,
        string passwordHash, UserRole role = UserRole.Passenger)
    {
        return new User
        {
            FullName = Guard.NotEmpty(fullName, "Full name", 150),
            Email = email,
            PhoneNumber = phoneNumber,
            PasswordHash = Guard.NotEmpty(passwordHash, "Password hash", 500),
            Role = role
        };
    }

    public void UpdateProfile(string fullName) =>
        FullName = Guard.NotEmpty(fullName, "Full name", 150);

    public void ChangeEmail(EmailAddress email)
    {
        if (Email == email) return;
        Email = email;
        EmailConfirmed = false;
    }

    public void ChangePhoneNumber(PhoneNumber phoneNumber)
    {
        if (PhoneNumber == phoneNumber) return;
        PhoneNumber = phoneNumber;
        PhoneConfirmed = false;
    }

    public void ConfirmEmail() => EmailConfirmed = true;
    public void ConfirmPhone() => PhoneConfirmed = true;

    /// <summary>Changing the password signs the user out everywhere.</summary>
    public void ChangePassword(string newPasswordHash)
    {
        PasswordHash = Guard.NotEmpty(newPasswordHash, "Password hash", 500);
        RevokeAllRefreshTokens("Password changed");
    }

    public void ChangeRole(UserRole role)
    {
        Role = role;
        RevokeAllRefreshTokens("Role changed"); // force a new token carrying the new role claim
    }

    public void Deactivate()
    {
        IsActive = false;
        RevokeAllRefreshTokens("Account deactivated");
    }

    public void Activate() => IsActive = true;

    public void EnsureCanLogin()
    {
        Guard.Against(IsDeleted, "Account no longer exists.");
        Guard.Against(!IsActive, "Account is deactivated.");
    }

    // ---- Refresh tokens ----

    public RefreshToken IssueRefreshToken(string token, DateTime expiresAt)
    {
        EnsureCanLogin();
        var refreshToken = RefreshToken.Create(Id, token, expiresAt);
        _refreshTokens.Add(refreshToken);
        return refreshToken;
    }

    /// <summary>Revokes the current token and issues its replacement (token rotation).</summary>
    public RefreshToken RotateRefreshToken(string currentToken, string newToken, DateTime newExpiresAt)
    {
        EnsureCanLogin();
        var current = _refreshTokens.FirstOrDefault(t => t.Token == currentToken)
            ?? throw new DomainException("Refresh token not found.");
        Guard.Against(!current.IsActive, "Refresh token is no longer valid.");

        var replacement = RefreshToken.Create(Id, newToken, newExpiresAt);
        current.Revoke("Replaced by new token", newToken);
        _refreshTokens.Add(replacement);
        return replacement;
    }

    public void RevokeRefreshToken(string token, string reason)
    {
        var existing = _refreshTokens.FirstOrDefault(t => t.Token == token)
            ?? throw new DomainException("Refresh token not found.");
        existing.Revoke(reason);
    }

    public void RevokeAllRefreshTokens(string reason)
    {
        foreach (var token in _refreshTokens.Where(t => t.IsActive))
            token.Revoke(reason);
    }
}
