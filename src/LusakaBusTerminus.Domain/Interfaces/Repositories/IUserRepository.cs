using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken ct = default);
    Task<User?> GetByPhoneAsync(PhoneNumber phone, CancellationToken ct = default);

    /// <summary>Loads the user with RefreshTokens, for login, refresh and logout.</summary>
    Task<User?> GetWithRefreshTokensAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Finds the user that owns this refresh token (RefreshTokens loaded).</summary>
    Task<User?> GetByRefreshTokenAsync(string token, CancellationToken ct = default);

    Task<bool> EmailExistsAsync(EmailAddress email, CancellationToken ct = default);
    Task<bool> PhoneExistsAsync(PhoneNumber phone, CancellationToken ct = default);
}
