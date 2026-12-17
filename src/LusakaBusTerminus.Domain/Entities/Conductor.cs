using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Conductor : BaseEntity, IAggregateRoot
{
    private readonly List<Trip> _trips = new();

    private Conductor() { }

    public Guid OperatorId { get; private set; }
    public Operator Operator { get; private set; } = null!;

    public Guid? UserId { get; private set; }
    public User? User { get; private set; }

    public string FullName { get; private set; } = null!;
    public PhoneNumber PhoneNumber { get; private set; } = null!;
    public NrcNumber? NationalId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public StaffStatus Status { get; private set; } = StaffStatus.Available;

    public IReadOnlyCollection<Trip> Trips => _trips.AsReadOnly();

    public static Conductor Register(Guid operatorId, string fullName, PhoneNumber phoneNumber,
        NrcNumber? nationalId = null, Guid? userId = null)
    {
        return new Conductor
        {
            OperatorId = Guard.NotEmptyGuid(operatorId, "Operator"),
            FullName = Guard.NotEmpty(fullName, "Full name", 150),
            PhoneNumber = phoneNumber,
            NationalId = nationalId,
            UserId = userId
        };
    }

    public void UpdateDetails(string fullName, PhoneNumber phoneNumber, NrcNumber? nationalId)
    {
        FullName = Guard.NotEmpty(fullName, "Full name", 150);
        PhoneNumber = phoneNumber;
        NationalId = nationalId;
    }

    public void LinkUser(Guid userId) => UserId = Guard.NotEmptyGuid(userId, "User");

    public void EnsureCanBeAssigned()
    {
        Guard.Against(!IsActive, $"Conductor {FullName} is not active.");
        Guard.Against(Status == StaffStatus.Suspended, $"Conductor {FullName} is suspended.");
    }

    public void MarkOnTrip() => Status = StaffStatusRules.Move(Status, StaffStatus.OnTrip, $"Conductor {FullName}");
    public void MarkAvailable() => Status = StaffStatusRules.Move(Status, StaffStatus.Available, $"Conductor {FullName}");
    public void PutOffDuty() => Status = StaffStatusRules.Move(Status, StaffStatus.OffDuty, $"Conductor {FullName}");
    public void Suspend() => Status = StaffStatusRules.Move(Status, StaffStatus.Suspended, $"Conductor {FullName}");
    public void Reinstate()
    {
        Guard.Against(Status != StaffStatus.Suspended, "Conductor is not suspended.");
        Status = StaffStatus.Available;
    }

    public void Deactivate()
    {
        Guard.Against(Status == StaffStatus.OnTrip, "Cannot deactivate a conductor who is on a trip.");
        IsActive = false;
    }

    public void Activate() => IsActive = true;
}
