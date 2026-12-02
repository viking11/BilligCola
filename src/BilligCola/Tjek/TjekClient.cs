using System.Globalization;
using System.Net.Http.Json;
using BilligCola.Options;
using Microsoft.Extensions.Options;

namespace BilligCola.Tjek;

public interface IOfferSource
{
    Task<IReadOnlyList<TjekOffer>> SearchAsync(string query, CancellationToken ct);
}

/// <summary>Searches eTilbudsavisen offers through Tjek's public API.</summary>
public sealed class TjekClient(HttpClient http, IOptions<AppOptions> options, TimeProvider time, ILogger<TjekClient> logger)
    : IOfferSource
{
    public const string BaseAddress = "https://squid-api.tjek.com/";

    // The search endpoint returns at most 100 results, ranked by relevance.
    private const int Limit = 100;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    public async Task<IReadOnlyList<TjekOffer>> SearchAsync(string query, CancellationToken ct)
    {
        var (lat, lng, radiusKm) = options.Value.GetSearchArea();
        var url = string.Create(CultureInfo.InvariantCulture,
            $"v2/offers/search?query={Uri.EscapeDataString(query)}&r_lat={lat}&r_lng={lng}&r_radius={(int)(radiusKm * 1000)}&limit={Limit}");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var offers = await http.GetFromJsonAsync<List<TjekOffer>>(url, TjekJson.Options, ct) ?? [];
                logger.LogInformation("Found {Count} offers for '{Query}'", offers.Count, query);
                return offers;
            }
            catch (Exception ex) when (attempt == 1 && !ct.IsCancellationRequested &&
                                       ex is HttpRequestException or TaskCanceledException)
            {
                logger.LogWarning(ex, "Fetching offers for '{Query}' failed, retrying in {Delay}", query, RetryDelay);
                await Task.Delay(RetryDelay, time, ct);
            }
        }
    }
}
