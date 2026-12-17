using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using LusakaBusTerminus.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context) { }

    public Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> GetByPhoneAsync(PhoneNumber phone, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(u => u.PhoneNumber == phone, ct);

    public Task<User?> GetWithRefreshTokensAsync(Guid userId, CancellationToken ct = default) =>
        Set.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Id == userId, ct);

    public Task<User?> GetByRefreshTokenAsync(string token, CancellationToken ct = default) =>
        Set.Include(u => u.RefreshTokens)
           .FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.Token == token), ct);

    public Task<bool> EmailExistsAsync(EmailAddress email, CancellationToken ct = default) =>
        Set.AnyAsync(u => u.Email == email, ct);

    public Task<bool> PhoneExistsAsync(PhoneNumber phone, CancellationToken ct = default) =>
        Set.AnyAsync(u => u.PhoneNumber == phone, ct);
}
