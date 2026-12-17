using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Events;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Trip : BaseEntity, IAggregateRoot
{
    private static readonly Dictionary<TripStatus, TripStatus[]> AllowedTransitions = new()
    {
        [TripStatus.Scheduled] = [TripStatus.Boarding, TripStatus.Cancelled],
        [TripStatus.Boarding]  = [TripStatus.Departed, TripStatus.Cancelled],
        [TripStatus.Departed]  = [TripStatus.Arrived],
        [TripStatus.Arrived]   = [TripStatus.Completed],
        [TripStatus.Completed] = [],
        [TripStatus.Cancelled] = [],
    };

    private readonly List<TripSeat> _seats = new();
    private readonly List<Booking> _bookings = new();
    private readonly List<BayAllocation> _bayAllocations = new();
    private readonly List<Parcel> _parcels = new();

    private Trip() { }

    public Guid OperatorId { get; private set; }
    public Operator Operator { get; private set; } = null!;

    public Guid RouteId { get; private set; }
    public Route Route { get; private set; } = null!;

    public Guid BusId { get; private set; }
    public Bus Bus { get; private set; } = null!;

    public Guid? DriverId { get; private set; }
    public Driver? Driver { get; private set; }

    public Guid? ConductorId { get; private set; }
    public Conductor? Conductor { get; private set; }

    public DateTime DepartureTime { get; private set; }
    public DateTime EstimatedArrivalTime { get; private set; }
    public DateTime? ActualDepartureTime { get; private set; }
    public DateTime? ActualArrivalTime { get; private set; }

    public Money BasePrice { get; private set; } = null!;
    public int TotalSeats { get; private set; }
    public int AvailableSeats { get; private set; }

    public TripStatus Status { get; private set; } = TripStatus.Scheduled;
    public string? Notes { get; private set; }

    public IReadOnlyCollection<TripSeat> Seats => _seats.AsReadOnly();
    public IReadOnlyCollection<Booking> Bookings => _bookings.AsReadOnly();
    public IReadOnlyCollection<BayAllocation> BayAllocations => _bayAllocations.AsReadOnly();
    public IReadOnlyCollection<Parcel> Parcels => _parcels.AsReadOnly();

    public int BookedSeats => TotalSeats - AvailableSeats;
    public bool IsFull => AvailableSeats == 0;
    public bool IsOpenForBooking => Status == TripStatus.Scheduled && DepartureTime > DateTime.UtcNow;

    // ======================= Creation =======================

    /// <summary>
    /// Schedules a trip and generates one seat per bus seat (1..Capacity).
    /// Needs operator, route and bus loaded; the bus needs its Documents loaded.
    /// All DateTimes are UTC.
    /// </summary>
    public static Trip Schedule(Operator op, Route route, Bus bus, DateTime departureTime,
        Money basePrice, DateTime? estimatedArrivalTime = null, string? notes = null)
    {
        op.EnsureCanOperate();
        Guard.Against(!route.IsActive, $"Route {route} is not active.");
        Guard.Against(bus.OperatorId != op.Id, "That bus does not belong to this operator.");
        Guard.Against(departureTime <= DateTime.UtcNow, "Departure time must be in the future.");
        Guard.Against(basePrice.IsZero, "Base price must be greater than zero.");

        var arrival = estimatedArrivalTime ?? route.CalculateEstimatedArrival(departureTime);
        Guard.Against(arrival <= departureTime, "Estimated arrival must be after departure.");

        bus.EnsureCanBeScheduled(arrival);

        var trip = new Trip
        {
            OperatorId = op.Id,
            Operator = op,
            RouteId = route.Id,
            Route = route,
            BusId = bus.Id,
            Bus = bus,
            DepartureTime = departureTime,
            EstimatedArrivalTime = arrival,
            BasePrice = basePrice,
            TotalSeats = bus.Capacity,
            AvailableSeats = bus.Capacity,
            Notes = Guard.OptionalText(notes, "Notes", 1000)
        };

        for (var i = 1; i <= bus.Capacity; i++)
            trip._seats.Add(TripSeat.Create(trip.Id, SeatNumber.Create(i)));

        trip.Raise(new TripScheduledEvent(trip.Id, route.Id, departureTime));
        return trip;
    }

    // ======================= Crew & schedule changes =======================

    public void AssignDriver(Driver driver)
    {
        EnsureStatus(TripStatus.Scheduled);
        Guard.Against(driver.OperatorId != OperatorId, "Driver belongs to a different operator.");
        driver.EnsureCanBeAssigned(EstimatedArrivalTime);

        DriverId = driver.Id;
        Driver = driver;
    }

    public void AssignConductor(Conductor conductor)
    {
        EnsureStatus(TripStatus.Scheduled);
        Guard.Against(conductor.OperatorId != OperatorId, "Conductor belongs to a different operator.");
        conductor.EnsureCanBeAssigned();

        ConductorId = conductor.Id;
        Conductor = conductor;
    }

    /// <summary>Keeps the original duration when no new arrival time is supplied.</summary>
    public void Reschedule(DateTime newDeparture, DateTime? newEstimatedArrival = null)
    {
        EnsureStatus(TripStatus.Scheduled);
        Guard.Against(newDeparture <= DateTime.UtcNow, "New departure time must be in the future.");

        var arrival = newEstimatedArrival ?? newDeparture + (EstimatedArrivalTime - DepartureTime);
        Guard.Against(arrival <= newDeparture, "Estimated arrival must be after departure.");

        RequireBus().EnsureCanBeScheduled(arrival);

        var old = DepartureTime;
        DepartureTime = newDeparture;
        EstimatedArrivalTime = arrival;
        Raise(new TripRescheduledEvent(Id, old, newDeparture));
    }

    /// <summary>Existing bookings keep the price they paid; only new bookings use the new price.</summary>
    public void ChangePrice(Money newPrice)
    {
        EnsureStatus(TripStatus.Scheduled);
        Guard.Against(newPrice.IsZero, "Base price must be greater than zero.");
        BasePrice = newPrice;
    }

    public void AddNote(string note)
    {
        var text = Guard.NotEmpty(note, "Note", 500);
        Notes = string.IsNullOrWhiteSpace(Notes) ? text : $"{Notes}\n{text}";
    }

    // ======================= Status workflow =======================

    public void OpenBoarding() => Transition(TripStatus.Boarding);

    /// <summary>Needs Bus (and Driver / Conductor when assigned) loaded.</summary>
    public void Depart(DateTime? actualDeparture = null)
    {
        Guard.Against(DriverId is null, "Assign a driver before the trip departs.");
        Guard.Against(Status != TripStatus.Boarding, $"A trip must be Boarding before it departs (currently {Status}).");

        var bus = RequireBus();
        var driver = RequireDriver();
        var conductor = RequireConductor();

        bus.MarkOnTrip();
        driver!.MarkOnTrip();
        conductor?.MarkOnTrip();

        Transition(TripStatus.Departed);
        ActualDepartureTime = actualDeparture ?? DateTime.UtcNow;
    }

    public void Arrive(DateTime? actualArrival = null)
    {
        Guard.Against(Status != TripStatus.Departed, $"Only a departed trip can arrive (currently {Status}).");

        var bus = RequireBus();
        var driver = RequireDriver();
        var conductor = RequireConductor();

        bus.MarkAvailable();
        driver?.MarkAvailable();
        conductor?.MarkAvailable();

        Transition(TripStatus.Arrived);
        ActualArrivalTime = actualArrival ?? DateTime.UtcNow;
    }

    public void Complete() => Transition(TripStatus.Completed);

    /// <summary>
    /// Raises TripCancelledEvent; a handler should cancel each booking with operatorInitiated = true
    /// and trigger refunds.
    /// </summary>
    public void Cancel(string reason)
    {
        var why = Guard.NotEmpty(reason, "Cancellation reason", 500);
        Transition(TripStatus.Cancelled);
        AddNote($"Cancelled: {why}");
        Raise(new TripCancelledEvent(Id, why));
    }

    // ======================= Seats =======================

    public TripSeat GetSeat(SeatNumber seatNumber)
    {
        EnsureSeatsLoaded();
        return _seats.FirstOrDefault(s => s.SeatNumber == seatNumber)
            ?? throw new DomainException($"Seat {seatNumber} does not exist on this trip.");
    }

    public void BlockSeat(SeatNumber seatNumber)
    {
        EnsureStatus(TripStatus.Scheduled, TripStatus.Boarding);
        GetSeat(seatNumber).Block();
        RecalculateAvailability();
    }

    public void UnblockSeat(SeatNumber seatNumber)
    {
        EnsureStatus(TripStatus.Scheduled, TripStatus.Boarding);
        GetSeat(seatNumber).Unblock();
        RecalculateAvailability();
    }

    /// <summary>Frees seats whose unpaid hold has lapsed. Safe to run from a background job.</summary>
    public int ReleaseExpiredReservations(DateTime? now = null)
    {
        EnsureSeatsLoaded();
        var time = now ?? DateTime.UtcNow;
        var expired = _seats.Where(s => s.IsReservationExpired(time)).ToList();
        foreach (var seat in expired) seat.Release();
        if (expired.Count > 0) RecalculateAvailability();
        return expired.Count;
    }

    // The three methods below are driven by Booking so seat state and booking state stay in step.

    internal IReadOnlyList<TripSeat> ReserveSeats(Guid bookingId, IEnumerable<SeatNumber> seatNumbers, DateTime holdUntil)
    {
        Guard.Against(!IsOpenForBooking, "This trip is not open for booking.");
        EnsureSeatsLoaded();
        ReleaseExpiredReservations();

        var requested = seatNumbers.ToList();
        Guard.Against(requested.Count == 0, "Select at least one seat.");
        Guard.Against(requested.Distinct().Count() != requested.Count, "The same seat was selected twice.");

        var seats = requested.Select(GetSeat).ToList();
        var unavailable = seats.Where(s => s.Status != SeatStatus.Available).Select(s => s.SeatNumber.Value).ToList();
        if (unavailable.Count > 0) throw new SeatUnavailableException(unavailable);

        foreach (var seat in seats) seat.Reserve(bookingId, holdUntil);
        RecalculateAvailability();
        return seats;
    }

    internal void ConfirmSeats(Guid bookingId, IEnumerable<SeatNumber> seatNumbers)
    {
        foreach (var number in seatNumbers)
            GetSeat(number).Book(bookingId); // throws if the hold was lost
        RecalculateAvailability();
    }

    internal void ReleaseSeats(Guid bookingId)
    {
        EnsureSeatsLoaded();
        foreach (var seat in _seats.Where(s => s.BookingId == bookingId))
            seat.Release();
        RecalculateAvailability();
    }

    // ======================= Helpers =======================

    private void RecalculateAvailability() =>
        AvailableSeats = _seats.Count(s => s.Status == SeatStatus.Available);

    private void Transition(TripStatus next)
    {
        if (!AllowedTransitions[Status].Contains(next))
            throw new DomainException($"A trip cannot move from {Status} to {next}.");

        var previous = Status;
        Status = next;
        Raise(new TripStatusChangedEvent(Id, previous, next));
    }

    private void EnsureStatus(params TripStatus[] allowed) =>
        Guard.Against(!allowed.Contains(Status),
            $"This action is only allowed while the trip is {string.Join(" or ", allowed)} (currently {Status}).");

    private void EnsureSeatsLoaded() =>
        Guard.Against(_seats.Count != TotalSeats,
            "Trip.Seats must be loaded (Include) before working with seats.");

    private Bus RequireBus() =>
        Bus ?? throw new InvalidOperationException("Trip.Bus must be loaded (Include) for this operation.");

    private Driver? RequireDriver() =>
        DriverId is null ? null
        : Driver ?? throw new InvalidOperationException("Trip.Driver must be loaded (Include) for this operation.");

    private Conductor? RequireConductor() =>
        ConductorId is null ? null
        : Conductor ?? throw new InvalidOperationException("Trip.Conductor must be loaded (Include) for this operation.");
}
