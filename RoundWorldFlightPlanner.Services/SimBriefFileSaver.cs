using RoundWorldFlightPlanner.Core.Models;

namespace RoundWorldFlightPlanner.Services;

/// <summary>Saves a leg's SimBrief files (MSFS flight plan and PDF briefing) under the trip's own file name.</summary>
public class SimBriefFileSaver(HttpClient httpClient)
{
    public static string FileNameFor(FlightLeg leg) => $"Round the World Trip Leg {leg.SequenceNumber}";

    /// <summary>Returns the paths written. A file SimBrief didn't offer is simply skipped; re-pulling a leg overwrites its files.</summary>
    public async Task<IReadOnlyList<string>> SaveAsync(SimBriefOfp ofp, FlightLeg leg, string folder, CancellationToken cancellationToken = default)
    {
        var saved = new List<string>();
        foreach (var (url, extension) in new[] { (ofp.PlnUrl, ".pln"), (ofp.PdfUrl, ".pdf") })
        {
            // Only ever download from SimBrief itself, whatever the response claims.
            if (url is null || url.Scheme != Uri.UriSchemeHttps || !IsSimBriefHost(url.Host))
            {
                continue;
            }

            var bytes = await httpClient.GetByteArrayAsync(url, cancellationToken);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, FileNameFor(leg) + extension);
            await File.WriteAllBytesAsync(path, bytes, cancellationToken);
            saved.Add(path);
        }

        return saved;
    }

    private static bool IsSimBriefHost(string host) =>
        host.Equals("simbrief.com", StringComparison.OrdinalIgnoreCase)
        || host.EndsWith(".simbrief.com", StringComparison.OrdinalIgnoreCase);
}
