using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using LusakaBusTerminus.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class BusRepository : Repository<Bus>, IBusRepository
{
    public BusRepository(ApplicationDbContext context) : base(context) { }

    public Task<Bus?> GetWithDocumentsAsync(Guid busId, CancellationToken ct = default) =>
        Set.Include(b => b.Documents).FirstOrDefaultAsync(b => b.Id == busId, ct);

    public Task<bool> RegistrationExistsAsync(PlateNumber registration, CancellationToken ct = default) =>
        Set.AnyAsync(b => b.RegistrationNumber == registration, ct);

    public Task<bool> HasOverlappingTripAsync(Guid busId, DateTime from, DateTime to,
        Guid? excludeTripId = null, CancellationToken ct = default) =>
        Context.Trips.AnyAsync(t =>
            t.BusId == busId &&
            t.Status != TripStatus.Cancelled &&
            (excludeTripId == null || t.Id != excludeTripId) &&
            t.DepartureTime < to &&
            t.EstimatedArrivalTime > from, ct);

    /// <summary>Includes buses whose required documents have already expired and were not renewed.</summary>
    public async Task<IReadOnlyList<Bus>> GetWithDocumentsExpiringWithinAsync(int days, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.Date.AddDays(days);

        var candidates = await Set
            .Include(b => b.Documents)
            .Where(b => b.IsActive && b.Documents.Any(d => d.ExpiryDate <= cutoff))
            .ToListAsync(ct);

        // A renewed document supersedes the old one, so only flag a bus when the *latest* document
        // of a required type is the one running out.
        return candidates
            .Where(b => b.Documents
                .Where(d => Bus.RequiredDocuments.Contains(d.Type))
                .GroupBy(d => d.Type)
                .Any(g => g.Max(d => d.ExpiryDate) <= cutoff))
            .ToList();
    }
}
