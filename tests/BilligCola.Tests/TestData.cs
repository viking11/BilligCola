using System.Text.Json;
using BilligCola.Options;
using BilligCola.Pricing;
using BilligCola.Tjek;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BilligCola.Tests;

internal static class TestData
{
    /// <summary>The fixtures were captured from the live API on 2026-12-02.</summary>
    public static readonly DateTimeOffset FixtureNow = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    public static List<TjekOffer> LoadFixture(string name) =>
        JsonSerializer.Deserialize<List<TjekOffer>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)), TjekJson.Options)!;

    public static CheapestFinder Finder(AppOptions? options = null) =>
        new(Microsoft.Extensions.Options.Options.Create(options ?? new AppOptions()), NullLogger<CheapestFinder>.Instance);

    public static TjekOffer Offer(
        string heading,
        decimal price,
        string? description = null,
        string? unit = "cl",
        decimal? size = 33,
        decimal? pieces = 24,
        string dealer = "Netto",
        string currency = "DKK",
        string[]? markets = null,
        DateTimeOffset? from = null,
        DateTimeOffset? till = null) =>
        new(
            Id: Guid.NewGuid().ToString("N"),
            Heading: heading,
            Description: description,
            Pricing: new TjekPricing(price, null, currency),
            Quantity: new TjekQuantity(new TjekUnit(unit), new TjekRange(size, size), new TjekRange(pieces, pieces)),
            RunFrom: from ?? FixtureNow.AddDays(-1),
            RunTill: till ?? FixtureNow.AddDays(3),
            Dealer: new TjekDealer(dealer, new TjekCountry("DK"),
                (markets ?? ["DK"]).Select(m => new TjekMarket(dealer, m)).ToList()));
}
