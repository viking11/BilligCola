using System.Globalization;
using System.Text;
using BilligCola.Pricing;

namespace BilligCola.Notifications;

/// <summary>The outcome for one product: the cheapest offer, none found, or a failed lookup.</summary>
public sealed record ProductResult(string Product, PricedOffer? Cheapest, bool FetchFailed = false);

public static class MessageFormatter
{
    public const string Title = "Billigste cola i dag";

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    public static string Format(IEnumerable<ProductResult> results, TimeZoneInfo timeZone)
    {
        var sb = new StringBuilder();
        foreach (var r in results)
        {
            if (sb.Length > 0)
                sb.Append('\n');

            if (r.FetchFailed)
            {
                sb.Append($"{r.Product}: kunne ikke hente tilbud");
                continue;
            }
            if (r.Cheapest is not { } c)
            {
                sb.Append($"{r.Product}: ingen tilbud fundet");
                continue;
            }

            var until = TimeZoneInfo.ConvertTime(c.ValidUntil, timeZone);
            var volume = c.UnitPrice.Volume is { } v ? $" for {FormatVolume(v)}" : "";
            sb.Append(string.Format(Danish, "{0}: {1} – {2:N2} kr{3} ({4:N2} kr/L), gælder til {5}",
                r.Product, c.Dealer, c.Price, volume, c.UnitPrice.PricePerLitre,
                until.ToString("d'/'M", CultureInfo.InvariantCulture)));
            sb.Append($"\n  {c.Heading}");
        }
        return sb.ToString();
    }

    public static string FormatVolume(Volume v)
    {
        var size = v.UnitLitres < 1
            ? (v.UnitLitres * 100).ToString("0.#", Danish) + " cl"
            : v.UnitLitres.ToString("0.##", Danish) + " l";
        return v.Pieces > 1 ? $"{v.Pieces}×{size}" : size;
    }
}
