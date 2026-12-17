using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using LusakaBusTerminus.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class BookingRepository : Repository<Booking>, IBookingRepository
{
    public BookingRepository(ApplicationDbContext context) : base(context) { }

    /// <summary>
    /// Everything Booking's behavior touches: Tickets, Payments, and the Trip with its Seats
    /// (confirm/cancel/expire change seats). Split into separate queries to avoid a row explosion.
    /// </summary>
    private IQueryable<Booking> Detailed() =>
        Set.Include(b => b.Tickets)
           .Include(b => b.Payments)
           .Include(b => b.Trip).ThenInclude(t => t.Seats)
           .AsSplitQuery();

    public Task<Booking?> GetWithDetailsAsync(Guid bookingId, CancellationToken ct = default) =>
        Detailed().FirstOrDefaultAsync(b => b.Id == bookingId, ct);

    public Task<Booking?> GetByReferenceAsync(BookingReference reference, CancellationToken ct = default) =>
        Detailed().FirstOrDefaultAsync(b => b.BookingReference == reference, ct);

    public Task<Booking?> GetByPaymentIdAsync(Guid paymentId, CancellationToken ct = default) =>
        Detailed().FirstOrDefaultAsync(b => b.Payments.Any(p => p.Id == paymentId), ct);

    public Task<Booking?> GetByExternalTransactionIdAsync(string externalTransactionId, CancellationToken ct = default) =>
        Detailed().FirstOrDefaultAsync(b => b.Payments.Any(p => p.ExternalTransactionId == externalTransactionId), ct);

    // Ticket.Validate needs Booking.Status and Trip.Status; both are loaded and EF links them to the ticket.
    public Task<Booking?> GetByTicketQrCodeAsync(string qrCodeData, CancellationToken ct = default) =>
        Detailed().FirstOrDefaultAsync(b => b.Tickets.Any(t => t.QRCodeData == qrCodeData), ct);

    public async Task<IReadOnlyList<Booking>> GetExpiredPendingAsync(DateTime now, int batchSize = 50,
        CancellationToken ct = default) =>
        await Detailed()
            .Where(b => b.Status == BookingStatus.Pending && b.ExpiresAt <= now)
            .OrderBy(b => b.ExpiresAt)
            .Take(batchSize)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> GetActiveByTripAsync(Guid tripId, CancellationToken ct = default) =>
        await Detailed()
            .Where(b => b.TripId == tripId &&
                        (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed))
            .ToListAsync(ct);
}
