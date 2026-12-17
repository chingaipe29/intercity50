using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.Entities;

public class Route : BaseEntity, IAggregateRoot
{
    private readonly List<Trip> _trips = new();

    private Route() { }

    public string Origin { get; private set; } = null!;
    public string Destination { get; private set; } = null!;
    public string? OriginTerminal { get; private set; }
    public string? DestinationTerminal { get; private set; }
    public decimal? DistanceKm { get; private set; }
    public int? EstimatedDurationMinutes { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<Trip> Trips => _trips.AsReadOnly();

    public static Route Create(string origin, string destination, string? originTerminal = null,
        string? destinationTerminal = null, decimal? distanceKm = null, int? estimatedDurationMinutes = null)
    {
        var route = new Route();
        route.Apply(origin, destination, originTerminal, destinationTerminal, distanceKm, estimatedDurationMinutes);
        return route;
    }

    public void Update(string origin, string destination, string? originTerminal,
        string? destinationTerminal, decimal? distanceKm, int? estimatedDurationMinutes) =>
        Apply(origin, destination, originTerminal, destinationTerminal, distanceKm, estimatedDurationMinutes);

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    /// <summary>Departure + the route's usual duration. Throws if the route has no duration set.</summary>
    public DateTime CalculateEstimatedArrival(DateTime departure)
    {
        Guard.Against(EstimatedDurationMinutes is null,
            $"Route {Origin} → {Destination} has no estimated duration; supply an arrival time explicitly.");
        return departure.AddMinutes(EstimatedDurationMinutes!.Value);
    }

    public override string ToString() => $"{Origin} → {Destination}";

    private void Apply(string origin, string destination, string? originTerminal,
        string? destinationTerminal, decimal? distanceKm, int? durationMinutes)
    {
        var o = Guard.NotEmpty(origin, "Origin", 100);
        var d = Guard.NotEmpty(destination, "Destination", 100);
        Guard.Against(string.Equals(o, d, StringComparison.OrdinalIgnoreCase),
            "Origin and destination must be different.");
        Guard.Against(distanceKm is <= 0, "Distance must be greater than zero.");
        Guard.Against(durationMinutes is <= 0, "Duration must be greater than zero.");

        Origin = o;
        Destination = d;
        OriginTerminal = Guard.OptionalText(originTerminal, "Origin terminal", 100);
        DestinationTerminal = Guard.OptionalText(destinationTerminal, "Destination terminal", 100);
        DistanceKm = distanceKm;
        EstimatedDurationMinutes = durationMinutes;
    }
}
