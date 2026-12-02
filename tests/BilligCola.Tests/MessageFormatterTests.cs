using BilligCola.Notifications;
using BilligCola.Pricing;

namespace BilligCola.Tests;

public class MessageFormatterTests
{
    private static readonly TimeZoneInfo Copenhagen = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

    [Fact]
    public void Formats_results_in_danish()
    {
        var netto = new PricedOffer("Netto", "Coca-Cola, Fanta eller Squash sodavand", 59m,
            new UnitPrice(59m / 7.92m, new Volume(24, 0.33m)),
            new DateTimeOffset(2026, 12, 4, 23, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 11, 22, 59, 59, TimeSpan.Zero));

        var message = MessageFormatter.Format(
        [
            new ProductResult("Coca-Cola", netto),
            new ProductResult("Pepsi Max", null),
            new ProductResult("Faxe Kondi", null, FetchFailed: true),
        ], Copenhagen);

        Assert.Equal(
            "Coca-Cola: Netto – 59,00 kr for 24×33 cl (7,45 kr/L), gælder til 11/12\n" +
            "  Coca-Cola, Fanta eller Squash sodavand\n" +
            "Pepsi Max: ingen tilbud fundet\n" +
            "Faxe Kondi: kunne ikke hente tilbud",
            message);
    }

    [Theory]
    [InlineData(24, 0.33, "24×33 cl")]
    [InlineData(1, 1.5, "1,5 l")]
    [InlineData(6, 1.25, "6×1,25 l")]
    [InlineData(1, 0.5, "50 cl")]
    public void Formats_volumes(int pieces, double litres, string expected)
    {
        Assert.Equal(expected, MessageFormatter.FormatVolume(new Volume(pieces, (decimal)litres)));
    }

    [Fact]
    public void Omits_volume_when_unknown()
    {
        var offer = new PricedOffer("Netto", "Coca-Cola", 50m, new UnitPrice(6.25m, null),
            DateTimeOffset.MinValue, new DateTimeOffset(2026, 12, 4, 22, 59, 59, TimeSpan.Zero));

        var message = MessageFormatter.Format([new ProductResult("Coca-Cola", offer)], Copenhagen);

        Assert.StartsWith("Coca-Cola: Netto – 50,00 kr (6,25 kr/L), gælder til 4/12", message);
    }
}
