using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Events;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Parcel : BaseEntity, IAggregateRoot
{
    public const decimal MaxWeightKg = 100m; // Placeholder limit: adjust to your terminal's policy

    private static readonly Dictionary<ParcelStatus, ParcelStatus[]> AllowedTransitions = new()
    {
        [ParcelStatus.Received]  = [ParcelStatus.InTransit, ParcelStatus.Returned],
        [ParcelStatus.InTransit] = [ParcelStatus.Arrived],
        [ParcelStatus.Arrived]   = [ParcelStatus.Collected, ParcelStatus.Returned],
        [ParcelStatus.Collected] = [],
        [ParcelStatus.Returned]  = [],
    };

    private readonly List<ParcelStatusHistory> _statusHistory = new();

    private Parcel() { }

    public Guid TripId { get; private set; }
    public Trip Trip { get; private set; } = null!;

    public TrackingNumber TrackingNumber { get; private set; } = null!;
    public string SenderName { get; private set; } = null!;
    public PhoneNumber SenderPhone { get; private set; } = null!;
    public string RecipientName { get; private set; } = null!;
    public PhoneNumber RecipientPhone { get; private set; } = null!;

    public string Origin { get; private set; } = null!;
    public string Destination { get; private set; } = null!;

    public decimal WeightKg { get; private set; }
    public string? Description { get; private set; }
    public Money Fee { get; private set; } = null!;

    public ParcelStatus Status { get; private set; } = ParcelStatus.Received;

    public DateTime? CollectedAt { get; private set; }
    public string? CollectedByName { get; private set; }

    public IReadOnlyCollection<ParcelStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    /// <summary>Accepts a parcel at the counter for a trip that has not left yet.</summary>
    public static Parcel Receive(Trip trip, string senderName, PhoneNumber senderPhone,
        string recipientName, PhoneNumber recipientPhone, string origin, string destination,
        decimal weightKg, Money fee, string? description = null, Guid? receivedByUserId = null)
    {
        Guard.Against(trip.Status is not (TripStatus.Scheduled or TripStatus.Boarding),
            "Parcels can only be accepted for trips that have not departed.");
        Guard.Against(weightKg <= 0, "Weight must be greater than zero.");
        Guard.Against(weightKg > MaxWeightKg, $"Parcels over {MaxWeightKg} kg are not accepted.");

        var from = Guard.NotEmpty(origin, "Origin", 100);
        var to = Guard.NotEmpty(destination, "Destination", 100);
        Guard.Against(string.Equals(from, to, StringComparison.OrdinalIgnoreCase),
            "Origin and destination must be different.");

        var parcel = new Parcel
        {
            TripId = trip.Id,
            Trip = trip,
            TrackingNumber = TrackingNumber.Generate(),
            SenderName = Guard.NotEmpty(senderName, "Sender name", 150),
            SenderPhone = senderPhone,
            RecipientName = Guard.NotEmpty(recipientName, "Recipient name", 150),
            RecipientPhone = recipientPhone,
            Origin = from,
            Destination = to,
            WeightKg = weightKg,
            Fee = fee,
            Description = Guard.OptionalText(description, "Description", 500)
        };

        parcel._statusHistory.Add(ParcelStatusHistory.Record(parcel.Id, ParcelStatus.Received, "Parcel received", receivedByUserId));
        return parcel;
    }

    public void MarkInTransit(Guid? changedByUserId = null, string? notes = null) =>
        ChangeStatus(ParcelStatus.InTransit, notes, changedByUserId);

    public void MarkArrived(Guid? changedByUserId = null, string? notes = null) =>
        ChangeStatus(ParcelStatus.Arrived, notes, changedByUserId);

    public void Collect(string collectedByName, Guid? changedByUserId = null, string? notes = null)
    {
        var name = Guard.NotEmpty(collectedByName, "Collector name", 150);
        ChangeStatus(ParcelStatus.Collected, notes ?? $"Collected by {name}", changedByUserId);
        CollectedAt = DateTime.UtcNow;
        CollectedByName = name;
    }

    public void Return(string reason, Guid? changedByUserId = null) =>
        ChangeStatus(ParcelStatus.Returned, Guard.NotEmpty(reason, "Reason", 500), changedByUserId);

    private void ChangeStatus(ParcelStatus next, string? notes, Guid? changedByUserId)
    {
        if (!AllowedTransitions[Status].Contains(next))
            throw new DomainException($"A parcel cannot move from {Status} to {next}.");

        var previous = Status;
        Status = next;
        _statusHistory.Add(ParcelStatusHistory.Record(Id, next, notes, changedByUserId));
        Raise(new ParcelStatusChangedEvent(Id, TrackingNumber.Value, previous, next));
    }
}
