using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface IBookingRepository : IRepository<Booking>
{
    /// <summary>Booking with Tickets, Payments and Trip (incl. Seats) loaded.</summary>
    Task<Booking?> GetWithDetailsAsync(Guid bookingId, CancellationToken ct = default);

    Task<Booking?> GetByReferenceAsync(BookingReference reference, CancellationToken ct = default);

    /// <summary>For payment callbacks: finds the booking that owns this payment (full details loaded).</summary>
    Task<Booking?> GetByPaymentIdAsync(Guid paymentId, CancellationToken ct = default);

    /// <summary>For provider webhooks that only know the provider's transaction id.</summary>
    Task<Booking?> GetByExternalTransactionIdAsync(string externalTransactionId, CancellationToken ct = default);

    /// <summary>Tickets are not aggregate roots, so scanning a QR code resolves through the booking.</summary>
    Task<Booking?> GetByTicketQrCodeAsync(string qrCodeData, CancellationToken ct = default);

    /// <summary>Pending bookings whose payment window has passed (with Trip + Seats), for Booking.Expire.</summary>
    Task<IReadOnlyList<Booking>> GetExpiredPendingAsync(DateTime now, int batchSize = 50, CancellationToken ct = default);

    /// <summary>Pending and Confirmed bookings on a trip, used when the trip is cancelled.</summary>
    Task<IReadOnlyList<Booking>> GetActiveByTripAsync(Guid tripId, CancellationToken ct = default);
}
