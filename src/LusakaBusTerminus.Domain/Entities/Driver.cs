using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Driver : BaseEntity, IAggregateRoot
{
    private readonly List<Trip> _trips = new();

    private Driver() { }

    public Guid OperatorId { get; private set; }
    public Operator Operator { get; private set; } = null!;

    public Guid? UserId { get; private set; }
    public User? User { get; private set; }

    public string FullName { get; private set; } = null!;
    public PhoneNumber PhoneNumber { get; private set; } = null!;
    public string LicenseNumber { get; private set; } = null!;
    public DateTime LicenseExpiryDate { get; private set; }
    public NrcNumber? NationalId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public StaffStatus Status { get; private set; } = StaffStatus.Available;

    public IReadOnlyCollection<Trip> Trips => _trips.AsReadOnly();

    public static Driver Register(Guid operatorId, string fullName, PhoneNumber phoneNumber,
        string licenseNumber, DateTime licenseExpiryDate, NrcNumber? nationalId = null, Guid? userId = null)
    {
        Guard.Against(licenseExpiryDate.Date <= DateTime.UtcNow.Date, "Driver's licence has already expired.");

        return new Driver
        {
            OperatorId = Guard.NotEmptyGuid(operatorId, "Operator"),
            FullName = Guard.NotEmpty(fullName, "Full name", 150),
            PhoneNumber = phoneNumber,
            LicenseNumber = Guard.NotEmpty(licenseNumber, "Licence number", 50).ToUpperInvariant(),
            LicenseExpiryDate = licenseExpiryDate,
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

    public void RenewLicense(DateTime newExpiryDate, string? newLicenseNumber = null)
    {
        Guard.Against(newExpiryDate.Date <= DateTime.UtcNow.Date, "New licence expiry must be in the future.");
        Guard.Against(newExpiryDate.Date <= LicenseExpiryDate.Date, "New expiry must be later than the current expiry.");
        LicenseExpiryDate = newExpiryDate;
        if (!string.IsNullOrWhiteSpace(newLicenseNumber))
            LicenseNumber = newLicenseNumber.Trim().ToUpperInvariant();
    }

    public bool IsLicenseValidOn(DateTime date) => date.Date <= LicenseExpiryDate.Date;

    /// <summary>Checks the driver can take a trip that finishes at <paramref name="tripEnd"/>.</summary>
    public void EnsureCanBeAssigned(DateTime tripEnd)
    {
        Guard.Against(!IsActive, $"Driver {FullName} is not active.");
        Guard.Against(Status == StaffStatus.Suspended, $"Driver {FullName} is suspended.");
        Guard.Against(!IsLicenseValidOn(tripEnd), $"Driver {FullName}'s licence expires before this trip ends.");
        // Overlapping-trip checks need a query, so they live in the application layer.
    }

    public void MarkOnTrip() => Status = StaffStatusRules.Move(Status, StaffStatus.OnTrip, $"Driver {FullName}");
    public void MarkAvailable() => Status = StaffStatusRules.Move(Status, StaffStatus.Available, $"Driver {FullName}");
    public void PutOffDuty() => Status = StaffStatusRules.Move(Status, StaffStatus.OffDuty, $"Driver {FullName}");
    public void Suspend() => Status = StaffStatusRules.Move(Status, StaffStatus.Suspended, $"Driver {FullName}");
    public void Reinstate()
    {
        Guard.Against(Status != StaffStatus.Suspended, "Driver is not suspended.");
        Status = StaffStatus.Available;
    }

    public void Deactivate()
    {
        Guard.Against(Status == StaffStatus.OnTrip, "Cannot deactivate a driver who is on a trip.");
        IsActive = false;
    }

    public void Activate() => IsActive = true;
}
