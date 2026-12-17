using LusakaBusTerminus.Domain.Enums;

namespace LusakaBusTerminus.Domain.Common;

/// <summary>Shared status rules for Driver and Conductor.</summary>
internal static class StaffStatusRules
{
    private static readonly Dictionary<StaffStatus, StaffStatus[]> Allowed = new()
    {
        [StaffStatus.Available] = [StaffStatus.OnTrip, StaffStatus.OffDuty, StaffStatus.Suspended],
        [StaffStatus.OnTrip]    = [StaffStatus.Available],
        [StaffStatus.OffDuty]   = [StaffStatus.Available, StaffStatus.Suspended],
        [StaffStatus.Suspended] = [StaffStatus.Available],
    };

    public static StaffStatus Move(StaffStatus current, StaffStatus next, string who)
    {
        if (!Allowed[current].Contains(next))
            throw new DomainException($"{who} cannot move from {current} to {next}.");
        return next;
    }
}
