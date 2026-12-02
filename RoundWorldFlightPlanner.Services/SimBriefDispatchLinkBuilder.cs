using System.Globalization;
using System.Text.Json;
using RoundWorldFlightPlanner.Core.Models;

namespace RoundWorldFlightPlanner.Services;

/// <summary>What the aircraft is actually carrying, before it's translated into SimBrief's mixed units.</summary>
public record SimBriefPayload(double EmptyWeightKg, int Passengers, double PassengerWeightKg, double CargoKg);

/// <summary>
/// Builds a SimBrief dispatch link that pre-fills one leg (no API key needed). The link is one-way:
/// the pilot clicks Generate on SimBrief, then the app pulls the plan back with <see cref="SimBriefService"/>.
/// </summary>
public static class SimBriefDispatchLinkBuilder
{
    private const double KgToLb = 2.20462262;

    /// <summary>The pilot and the wife.</summary>
    private const int Occupants = 2;

    private const double OccupantWeightLb = 200;

    /// <summary>Per-leg ID, so the plan for this leg can be fetched even after dispatching something else.</summary>
    public static string StaticIdFor(FlightLeg leg) => $"RWFP_{leg.Id}";

    public static SimBriefPayload BuildPayload(Aircraft aircraft, IReadOnlyCollection<CargoItem> cargo)
    {
        // Items shipped home are no longer aboard. An overweight total is sent as it really is, so
        // SimBrief shows the problem instead of it being hidden by a cap.
        var cargoKg = cargo.Where(c => !c.IsShippedHome).Sum(c => c.WeightKg);

        return new SimBriefPayload(aircraft.EmptyWeightKg, Occupants, OccupantWeightLb / KgToLb, cargoKg);
    }

    public static Uri Build(FlightLeg leg, Aircraft aircraft, SimBriefPayload payload)
    {
        var query = new List<(string Key, string Value)>
        {
            ("orig", leg.DepartureAirport!.Icao),
            ("dest", leg.ArrivalAirport!.Icao),
            ("type", TypeCodeFor(aircraft)),
            ("static_id", StaticIdFor(leg)),
            ("units", "KGS"),
            ("pax", payload.Passengers.ToString(CultureInfo.InvariantCulture)),
            // Unit not documented by SimBrief - assumed thousands of the selected units; confirm on a test dispatch.
            ("cargo", (payload.CargoKg / 1000).ToString("0.###", CultureInfo.InvariantCulture)),
            // Documented units: empty weight in thousands of lb, passenger weight in lb.
            ("acdata", JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["oew"] = Math.Round(payload.EmptyWeightKg * KgToLb / 1000, 3),
                ["paxwgt"] = (int)Math.Round(payload.PassengerWeightKg * KgToLb),
                ["bagwgt"] = 0, // bags are already counted in our cargo manifest
            })),
        };

        // The app never picks an alternate: SimBrief is told to choose one itself when the plan is generated.
        query.Add(("altn", "AUTO"));

        var encoded = string.Join("&", query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        return new Uri($"https://dispatch.simbrief.com/options/custom?{encoded}");
    }

    private static string TypeCodeFor(Aircraft aircraft) =>
        aircraft.Name.Contains("206", StringComparison.Ordinal) ? "C206" : "B350";
}
