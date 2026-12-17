using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Bus : BaseEntity, IAggregateRoot
{
    /// <summary>Documents a bus must hold (valid) before it can be scheduled.</summary>
    public static readonly BusDocumentType[] RequiredDocuments =
    [
        BusDocumentType.Insurance,
        BusDocumentType.FitnessCertificate,
        BusDocumentType.RoadTax,
        BusDocumentType.Permit
    ];

    private readonly List<BusDocument> _documents = new();
    private readonly List<Trip> _trips = new();

    private Bus() { }

    public Guid OperatorId { get; private set; }
    public Operator Operator { get; private set; } = null!;

    public PlateNumber RegistrationNumber { get; private set; } = null!;
    public string? FleetNumber { get; private set; }
    public string Make { get; private set; } = null!;
    public string Model { get; private set; } = null!;
    public int YearOfManufacture { get; private set; }
    public int Capacity { get; private set; }
    public string? BusType { get; private set; } // Standard, Luxury, Sleeper...
    public bool HasAirConditioning { get; private set; }
    public bool IsActive { get; private set; } = true;
    public BusStatus Status { get; private set; } = BusStatus.Available;

    public IReadOnlyCollection<BusDocument> Documents => _documents.AsReadOnly();
    public IReadOnlyCollection<Trip> Trips => _trips.AsReadOnly();

    public static Bus Register(Guid operatorId, PlateNumber registrationNumber, string make, string model,
        int yearOfManufacture, int capacity, bool hasAirConditioning = false,
        string? busType = null, string? fleetNumber = null)
    {
        ValidateYear(yearOfManufacture);
        ValidateCapacity(capacity);

        return new Bus
        {
            OperatorId = Guard.NotEmptyGuid(operatorId, "Operator"),
            RegistrationNumber = registrationNumber,
            Make = Guard.NotEmpty(make, "Make", 100),
            Model = Guard.NotEmpty(model, "Model", 100),
            YearOfManufacture = yearOfManufacture,
            Capacity = capacity,
            HasAirConditioning = hasAirConditioning,
            BusType = Guard.OptionalText(busType, "Bus type", 50),
            FleetNumber = Guard.OptionalText(fleetNumber, "Fleet number", 50)
        };
    }

    public void UpdateSpecs(string? fleetNumber, string? busType, bool hasAirConditioning)
    {
        FleetNumber = Guard.OptionalText(fleetNumber, "Fleet number", 50);
        BusType = Guard.OptionalText(busType, "Bus type", 50);
        HasAirConditioning = hasAirConditioning;
    }

    /// <summary>Seat layout is generated per trip, so capacity only changes while the bus is idle.</summary>
    public void ChangeCapacity(int capacity)
    {
        Guard.Against(Status == BusStatus.OnTrip, "Cannot change capacity while the bus is on a trip.");
        ValidateCapacity(capacity);
        Capacity = capacity;
    }

    // ---- Documents ----

    public BusDocument AddDocument(BusDocumentType type, string documentNumber,
        DateTime issueDate, DateTime expiryDate, string? fileUrl = null)
    {
        var document = BusDocument.Create(Id, type, documentNumber, issueDate, expiryDate, fileUrl);
        _documents.Add(document);
        return document;
    }

    /// <summary>The valid document of this type that expires last, if any.</summary>
    public BusDocument? GetValidDocument(BusDocumentType type, DateTime on) =>
        _documents.Where(d => d.Type == type && d.IsValidOn(on))
                  .OrderByDescending(d => d.ExpiryDate)
                  .FirstOrDefault();

    public IReadOnlyList<BusDocumentType> GetMissingDocuments(DateTime on) =>
        RequiredDocuments.Where(t => GetValidDocument(t, on) is null).ToList();

    public bool IsRoadworthy(DateTime on) => GetMissingDocuments(on).Count == 0;

    // ---- Scheduling / status ----

    /// <summary>
    /// Can this bus be put on a trip that finishes at <paramref name="tripEnd"/>?
    /// Requires Documents to be loaded. Overlapping-trip checks belong in the application layer (needs a query).
    /// </summary>
    public void EnsureCanBeScheduled(DateTime tripEnd)
    {
        Guard.Against(!IsActive, $"Bus {RegistrationNumber} is not active.");
        Guard.Against(Status is BusStatus.Maintenance or BusStatus.Inactive,
            $"Bus {RegistrationNumber} is currently {Status}.");

        var missing = GetMissingDocuments(tripEnd);
        Guard.Against(missing.Count > 0,
            $"Bus {RegistrationNumber} has missing or expired documents: {string.Join(", ", missing)}.");
    }

    public void MarkOnTrip()
    {
        Guard.Against(Status != BusStatus.Available, $"Bus {RegistrationNumber} is {Status}, not available.");
        Status = BusStatus.OnTrip;
    }

    public void MarkAvailable()
    {
        Guard.Against(Status != BusStatus.OnTrip, "Only a bus that is on a trip can be released.");
        Status = BusStatus.Available;
    }

    public void SendToMaintenance()
    {
        Guard.Against(Status == BusStatus.OnTrip, "Cannot send a bus to maintenance while it is on a trip.");
        Guard.Against(!IsActive, "Bus is inactive.");
        Status = BusStatus.Maintenance;
    }

    public void ReturnFromMaintenance()
    {
        Guard.Against(Status != BusStatus.Maintenance, "Bus is not in maintenance.");
        Status = BusStatus.Available;
    }

    public void Deactivate()
    {
        Guard.Against(Status == BusStatus.OnTrip, "Cannot deactivate a bus while it is on a trip.");
        IsActive = false;
        Status = BusStatus.Inactive;
    }

    public void Activate()
    {
        if (IsActive) return;
        IsActive = true;
        Status = BusStatus.Available;
    }

    private static void ValidateYear(int year) =>
        Guard.Against(year < 1980 || year > DateTime.UtcNow.Year + 1, "Year of manufacture is not valid.");

    private static void ValidateCapacity(int capacity) =>
        Guard.Against(capacity is < 1 or > 100, "Capacity must be between 1 and 100 seats.");
}
