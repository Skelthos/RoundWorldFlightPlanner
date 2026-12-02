namespace RoundWorldFlightPlanner.Core.Models;

/// <summary>An item on the persistent cargo manifest, e.g. one of the wife's outfits picked up on a shopping stop.</summary>
public class CargoItem
{
    public int Id { get; set; }
    public required string Description { get; set; }
    public double WeightKg { get; set; }
    public bool IsWifeOutfit { get; set; }

    /// <summary>True once the pilot ships this item home to fix weight &amp; balance - excluded from W&amp;B totals, but stays in the log.</summary>
    public bool IsShippedHome { get; set; }

    /// <summary>Only the wife's outfits can leave the aircraft - the pilot's are packed once at home and stay for the whole trip.</summary>
    public bool CanShipHome => IsWifeOutfit && !IsShippedHome;

    /// <summary>The leg whose arrival added this item. Null for luggage packed before departure.</summary>
    public int? AcquiredOnLegId { get; set; }
    public FlightLeg? AcquiredOnLeg { get; set; }

    /// <summary>
    /// Set only for starting luggage, which belongs to the trip rather than any leg - unflown legs get
    /// deleted and rebuilt by Refactor Route and diversions, which would take the luggage with them.
    /// </summary>
    public int? ItineraryId { get; set; }
    public Itinerary? Itinerary { get; set; }
}
