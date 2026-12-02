using BilligCola.Options;
using static BilligCola.Tests.TestData;

namespace BilligCola.Tests;

public class CheapestFinderTests
{
    [Fact]
    public void Picks_lowest_price_per_litre_not_lowest_pack_price()
    {
        var offers = new[]
        {
            Offer("Coca-Cola", 9, "1,5 liter", unit: "l", size: 1.5m, pieces: 1, dealer: "Netto"),      // 6,00 kr/L
            Offer("Coca-Cola", 65, "24 x 33 cl", dealer: "Bilka"),                                      // 8,21 kr/L
            Offer("Coca-Cola", 40, "6 x 1,5 l", unit: "l", size: 1.5m, pieces: 6, dealer: "REMA 1000"), // 4,44 kr/L
        };

        var best = Finder().FindCheapest("Coca-Cola", offers, FixtureNow)!;

        Assert.Equal("REMA 1000", best.Dealer);
    }

    [Fact]
    public void Ignores_offers_not_valid_now()
    {
        var offers = new[]
        {
            Offer("Coca-Cola", 1, "1,5 l", unit: "l", size: 1.5m, pieces: 1, dealer: "Future", from: FixtureNow.AddDays(2)),
            Offer("Coca-Cola", 1, "1,5 l", unit: "l", size: 1.5m, pieces: 1, dealer: "Expired", till: FixtureNow.AddDays(-1)),
            Offer("Coca-Cola", 65, "24 x 33 cl", dealer: "Bilka"),
        };

        Assert.Equal("Bilka", Finder().FindCheapest("Coca-Cola", offers, FixtureNow)!.Dealer);
    }

    [Fact]
    public void Ignores_border_shops_foreign_markets_and_other_currencies()
    {
        var offers = new[]
        {
            Offer("Coca-Cola", 40, "24 x 33 cl", dealer: "Calle"),
            Offer("Coca-Cola", 40, "24 x 33 cl", dealer: "Fakta Tyskland", markets: ["DK", "DE"]),
            Offer("Coca-Cola", 2, "2 l", unit: "l", size: 2, pieces: 1, dealer: "Kaufland", currency: "EUR"),
            Offer("Coca-Cola", 65, "24 x 33 cl", dealer: "Bilka"),
        };

        Assert.Equal("Bilka", Finder().FindCheapest("Coca-Cola", offers, FixtureNow)!.Dealer);
    }

    [Fact]
    public void Excluded_dealers_can_be_cleared()
    {
        var offers = new[] { Offer("Coca-Cola", 40, "24 x 33 cl", dealer: "Calle"), Offer("Coca-Cola", 65, "24 x 33 cl", dealer: "Bilka") };

        var best = Finder(new AppOptions { ExcludedDealers = "" }).FindCheapest("Coca-Cola", offers, FixtureNow)!;

        Assert.Equal("Calle", best.Dealer);
    }

    [Fact]
    public void Returns_null_when_nothing_matches()
    {
        Assert.Null(Finder().FindCheapest("Pepsi Max", [Offer("Coca-Cola", 65, "24 x 33 cl")], FixtureNow));
    }

    [Fact]
    public void Finds_cheapest_in_captured_coca_cola_response()
    {
        var best = Finder().FindCheapest("Coca-Cola", LoadFixture("coca-cola.json"), FixtureNow)!;

        Assert.Equal("Netto", best.Dealer);
        Assert.Equal(9m, best.Price);
        Assert.Equal(6.00m, Math.Round(best.UnitPrice.PricePerLitre, 2));
    }

    [Fact]
    public void Finds_cheapest_in_captured_pepsi_max_response()
    {
        var best = Finder().FindCheapest("Pepsi Max", LoadFixture("pepsi-max.json"), FixtureNow)!;

        // 365discount also sells 24 x 33 cl at 8,21 kr/L (65,00 kr); Løvbjerg wins the tie on pack price.
        // Cheaper border shops (CITTI, fakta Tyskland, Poetzsch) are excluded.
        Assert.Equal("Løvbjerg", best.Dealer);
        Assert.Equal(64.99m, best.Price);
        Assert.Equal(8.21m, Math.Round(best.UnitPrice.PricePerLitre, 2));
    }
}
