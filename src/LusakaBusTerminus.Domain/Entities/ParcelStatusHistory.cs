using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;

namespace LusakaBusTerminus.Domain.Entities;

/// <summary>Append-only audit trail; created only by Parcel.</summary>
public class ParcelStatusHistory : BaseEntity
{
    private ParcelStatusHistory() { }

    public Guid ParcelId { get; private set; }
    public Parcel Parcel { get; private set; } = null!;

    public ParcelStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public Guid? ChangedByUserId { get; private set; }

    internal static ParcelStatusHistory Record(Guid parcelId, ParcelStatus status, string? notes, Guid? changedByUserId) =>
        new()
        {
            ParcelId = parcelId,
            Status = status,
            Notes = Guard.OptionalText(notes, "Notes", 500),
            ChangedByUserId = changedByUserId
        };
}
