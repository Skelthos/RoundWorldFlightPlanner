using RoundWorldFlightPlanner.Core.Models;

namespace RoundWorldFlightPlanner.Services;

/// <summary>Luggage already aboard when the trip leaves home: 5-10 outfits for the pilot, 15-25 for the wife.</summary>
public class StartingCargoService(Random? random = null)
{
    private readonly Random _random = random ?? Random.Shared;

    public IReadOnlyList<CargoItem> Generate(int itineraryId)
    {
        var pilot = Pack(itineraryId, _random.Next(5, 11), isWife: false);
        var wife = Pack(itineraryId, _random.Next(15, 26), isWife: true);
        return [.. pilot, .. wife];
    }

    private IEnumerable<CargoItem> Pack(int itineraryId, int count, bool isWife) =>
        Enumerable.Range(1, count)
            .Select(n => new CargoItem
            {
                Description = $"{(isWife ? "Wife's" : "Pilot's")} outfit #{n} (packed at home)",
                WeightKg = OutfitWeightKg(),
                IsWifeOutfit = isWife,
                ItineraryId = itineraryId,
            })
            .ToList();

    /// <summary>3.0-8.0 kg, the same range as an outfit bought at a stop.</summary>
    private double OutfitWeightKg() => Math.Round(3 + _random.NextDouble() * 5, 1);
}
