using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;

namespace LusakaBusTerminus.Domain.Entities;

public class Notification : BaseEntity, IAggregateRoot
{
    private Notification() { }

    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;

    public string Title { get; private set; } = null!;
    public string Message { get; private set; } = null!;
    public NotificationType Type { get; private set; }

    /// <summary>Optional link back to the related entity (e.g. the booking id).</summary>
    public Guid? ReferenceId { get; private set; }
    public string? ReferenceType { get; private set; } // Booking, Trip, Parcel, Payment...

    public bool IsRead { get; private set; }
    public DateTime? ReadAt { get; private set; }

    /// <summary>Flags enum, stored as an int. Replaces the old comma-separated string.</summary>
    public NotificationChannels Channels { get; private set; } = NotificationChannels.InApp;

    public bool IsSent { get; private set; }
    public DateTime? SentAt { get; private set; }

    public NotificationPriority Priority { get; private set; } = NotificationPriority.Normal;
    public string? Metadata { get; private set; } // JSON

    public static Notification Create(Guid userId, string title, string message, NotificationType type,
        NotificationChannels channels = NotificationChannels.InApp,
        NotificationPriority priority = NotificationPriority.Normal,
        Guid? referenceId = null, string? referenceType = null, string? metadata = null)
    {
        Guard.Against(channels == NotificationChannels.None, "Choose at least one delivery channel.");
        Guard.Against(referenceId is not null && string.IsNullOrWhiteSpace(referenceType),
            "A reference type is required when a reference id is given.");

        return new Notification
        {
            UserId = Guard.NotEmptyGuid(userId, "User"),
            Title = Guard.NotEmpty(title, "Title", 150),
            Message = Guard.NotEmpty(message, "Message", 1000),
            Type = type,
            Channels = channels,
            Priority = priority,
            ReferenceId = referenceId,
            ReferenceType = Guard.OptionalText(referenceType, "Reference type", 50),
            Metadata = metadata
        };
    }

    public bool UsesChannel(NotificationChannels channel) => (Channels & channel) == channel;

    public void MarkAsRead()
    {
        if (IsRead) return;
        IsRead = true;
        ReadAt = DateTime.UtcNow;
    }

    public void MarkAsSent()
    {
        if (IsSent) return;
        IsSent = true;
        SentAt = DateTime.UtcNow;
    }
}
