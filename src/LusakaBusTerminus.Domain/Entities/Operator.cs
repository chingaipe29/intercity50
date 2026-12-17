using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Events;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Operator : BaseEntity, IAggregateRoot
{
    private readonly List<Bus> _buses = new();
    private readonly List<Driver> _drivers = new();
    private readonly List<Conductor> _conductors = new();
    private readonly List<Trip> _trips = new();

    private Operator() { }

    public string CompanyName { get; private set; } = null!;
    public string? TradingName { get; private set; }
    public string RegistrationNumber { get; private set; } = null!; // Business registration (PACRA)
    public string ContactPerson { get; private set; } = null!;
    public PhoneNumber Phone { get; private set; } = null!;
    public EmailAddress Email { get; private set; } = null!;
    public string? Address { get; private set; }
    public bool IsApproved { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }

    public Guid OwnerUserId { get; private set; }
    public User OwnerUser { get; private set; } = null!;

    public IReadOnlyCollection<Bus> Buses => _buses.AsReadOnly();
    public IReadOnlyCollection<Driver> Drivers => _drivers.AsReadOnly();
    public IReadOnlyCollection<Conductor> Conductors => _conductors.AsReadOnly();
    public IReadOnlyCollection<Trip> Trips => _trips.AsReadOnly();

    /// <summary>New operators start unapproved until a station/super admin approves them.</summary>
    public static Operator Register(Guid ownerUserId, string companyName, string registrationNumber,
        string contactPerson, PhoneNumber phone, EmailAddress email,
        string? tradingName = null, string? address = null)
    {
        return new Operator
        {
            OwnerUserId = Guard.NotEmptyGuid(ownerUserId, "Owner"),
            CompanyName = Guard.NotEmpty(companyName, "Company name", 200),
            RegistrationNumber = Guard.NotEmpty(registrationNumber, "Registration number", 50).ToUpperInvariant(),
            ContactPerson = Guard.NotEmpty(contactPerson, "Contact person", 150),
            Phone = phone,
            Email = email,
            TradingName = Guard.OptionalText(tradingName, "Trading name", 200),
            Address = Guard.OptionalText(address, "Address", 300)
        };
    }

    public void UpdateDetails(string companyName, string? tradingName, string contactPerson,
        PhoneNumber phone, EmailAddress email, string? address)
    {
        CompanyName = Guard.NotEmpty(companyName, "Company name", 200);
        TradingName = Guard.OptionalText(tradingName, "Trading name", 200);
        ContactPerson = Guard.NotEmpty(contactPerson, "Contact person", 150);
        Phone = phone;
        Email = email;
        Address = Guard.OptionalText(address, "Address", 300);
    }

    public void Approve(Guid approvedByUserId)
    {
        Guard.Against(IsApproved, "Operator is already approved.");
        IsApproved = true;
        ApprovedAt = DateTime.UtcNow;
        ApprovedByUserId = Guard.NotEmptyGuid(approvedByUserId, "Approver");
        Raise(new OperatorApprovedEvent(Id, approvedByUserId));
    }

    public void RevokeApproval()
    {
        Guard.Against(!IsApproved, "Operator is not approved.");
        IsApproved = false;
        ApprovedAt = null;
        ApprovedByUserId = null;
    }

    /// <summary>Called before an operator is allowed to schedule trips.</summary>
    public void EnsureCanOperate()
    {
        Guard.Against(IsDeleted, "Operator no longer exists.");
        Guard.Against(!IsApproved, "Operator has not been approved yet.");
    }
}
