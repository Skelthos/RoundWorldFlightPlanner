using RoundWorldFlightPlanner.Core;
using RoundWorldFlightPlanner.Core.Enums;
using RoundWorldFlightPlanner.Core.Models;

namespace RoundWorldFlightPlanner.Services;

/// <summary>
/// Prefers nearby GA/executive fields over big hubs: a large airport with a suitable neighbour is
/// replaced in the route, and landing at that neighbour still counts as visiting the hub's city.
/// Home and the themed reserve waypoints are never replaced.
/// </summary>
public class ExecutiveAirportService(RunwayPerformanceService runwayPerformance)
{
    private const double MetroRadiusNm = 35;

    private static readonly string[] MilitaryNameParts =
        ["Air Base", "AFB", "Air Force", "Naval", "Army", "Military", "Federal Airfield", "Air Station"];

    /// <summary>Each replaceable large airport's ID mapped to the GA field that stands in for it.</summary>
    public IReadOnlyDictionary<int, Airport> FindSubstitutes(IReadOnlyList<Airport> allAirports, Aircraft aircraft)
    {
        var fields = allAirports.Where(a => IsUsableGaField(a, aircraft)).ToList();
        var substitutes = new Dictionary<int, Airport>();
        var taken = new HashSet<int>();

        foreach (var hub in allAirports.Where(a => a.SizeClass == AirportSizeClass.LargeAirport && a.ReserveName is null).OrderBy(a => a.Icao))
        {
            // Same country, so a swap can never change which countries the route covers.
            var best = fields
                .Where(f => !taken.Contains(f.Id) && f.Country == hub.Country && f.ContinentCode == hub.ContinentCode)
                .Where(f => Math.Abs(f.Latitude - hub.Latitude) < 1)
                .Select(f => (Field: f, DistanceNm: GreatCircleMath.DistanceNm(hub, f)))
                .Where(c => c.DistanceNm <= MetroRadiusNm)
                .OrderBy(c => c.DistanceNm) // nearest field that can handle the aircraft
                .Select(c => c.Field)
                .FirstOrDefault();

            if (best is not null)
            {
                substitutes[hub.Id] = best;
                taken.Add(best.Id);
            }
        }

        return substitutes;
    }

    /// <summary>Points every not-yet-started leg that touches a replaceable hub at its stand-in.</summary>
    public void ApplyToRoute(Itinerary itinerary, IReadOnlyDictionary<int, Airport> substitutes)
    {
        var legs = itinerary.Legs.OrderBy(l => l.SequenceNumber).ToList();
        var used = legs.SelectMany(l => new[] { l.DepartureAirportId, l.ArrivalAirportId }).ToHashSet();

        for (var i = 0; i < legs.Count; i++)
        {
            var leg = legs[i];
            var next = i + 1 < legs.Count ? legs[i + 1] : null;
            if (leg.Phase != FlightPhase.NotStarted
                || (next is not null && next.Phase != FlightPhase.NotStarted)
                || !substitutes.TryGetValue(leg.ArrivalAirportId, out var field)
                || used.Contains(field.Id))
            {
                continue;
            }

            leg.ArrivalAirportId = field.Id;
            leg.ArrivalAirport = field;
            Remeasure(leg);

            if (next is not null)
            {
                next.DepartureAirportId = field.Id;
                next.DepartureAirport = field;
                Remeasure(next);
            }

            used.Add(field.Id);
        }
    }

    /// <summary>
    /// The airport whose city counts for shopping: the biggest hub (longest runway) near the field
    /// landed at, or the field itself when there is no hub nearby.
    /// </summary>
    public Airport ShoppingMarketFor(Airport landedAt, IReadOnlyList<Airport> allAirports) =>
        allAirports
            .Where(a => a.SizeClass == AirportSizeClass.LargeAirport && a.Country == landedAt.Country)
            .Where(a => GreatCircleMath.DistanceNm(landedAt, a) <= MetroRadiusNm)
            .OrderByDescending(a => a.LongestRunwayFt)
            .FirstOrDefault() ?? landedAt;

    private bool IsUsableGaField(Airport airport, Aircraft aircraft) =>
        airport.SizeClass != AirportSizeClass.LargeAirport
        && airport.IsPavedRunway
        && !MilitaryNameParts.Any(part => airport.Name.Contains(part, StringComparison.OrdinalIgnoreCase))
        && runwayPerformance.EvaluateTakeoff(aircraft, airport, aircraft.MaxGrossWeightKg) is { IsRunwayDataKnown: true, IsSufficient: true }
        && runwayPerformance.EvaluateLanding(aircraft, airport, aircraft.MaxGrossWeightKg) is { IsRunwayDataKnown: true, IsSufficient: true };

    private static void Remeasure(FlightLeg leg)
    {
        leg.PlannedDistanceNm = GreatCircleMath.DistanceNm(leg.DepartureAirport!, leg.ArrivalAirport!);
        leg.IsOceanCrossing = GreatCircleMath.SuggestIsOceanCrossing(leg.DepartureAirport!, leg.ArrivalAirport!, leg.PlannedDistanceNm);
    }
}
