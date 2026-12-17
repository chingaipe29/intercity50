namespace LusakaBusTerminus.Domain.Enums;

[Flags]
public enum NotificationChannels
{
    None = 0,
    InApp = 1,
    Sms = 2,
    Email = 4,
    Push = 8
}
