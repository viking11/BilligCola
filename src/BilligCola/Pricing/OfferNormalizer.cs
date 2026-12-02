using System.Globalization;
using System.Text.RegularExpressions;
using BilligCola.Tjek;

namespace BilligCola.Pricing;

/// <summary>A pack of <see cref="Pieces"/> units of <see cref="UnitLitres"/> each.</summary>
public sealed record Volume(int Pieces, decimal UnitLitres)
{
    public decimal TotalLitres => Pieces * UnitLitres;
}

/// <summary>An offer's price per litre, and the volume it was computed from (null if only the stated litre price was usable).</summary>
public sealed record UnitPrice(decimal PricePerLitre, Volume? Volume);

/// <summary>
/// Works out kr/L for an offer. The structured quantity from the API is often wrong
/// (a 24-pack listed as "33 cl x 1", "33 ml" for 33 cl cans, a per-bottle price with a 6-pack in the text),
/// so several candidate volumes are considered and cross-checked against the litre price printed in the text.
/// </summary>
public static partial class OfferNormalizer
{
    private const decimal MinPlausiblePerLitre = 1m;
    private const decimal MaxPlausiblePerLitre = 60m;
    private const decimal StatedPriceTolerance = 0.10m;

    public static UnitPrice? Normalize(TjekOffer offer)
    {
        if (offer.Pricing?.Price is not { } price || price <= 0)
            return null;

        var text = $"{offer.Heading} | {offer.Description}";
        var candidates = CandidateVolumes(offer.Quantity, text)
            .Where(v => v.TotalLitres > 0)
            .Select(v => new UnitPrice(price / v.TotalLitres, v))
            .Where(u => u.PricePerLitre is >= MinPlausiblePerLitre and <= MaxPlausiblePerLitre)
            .ToList();

        if (FindStatedLitrePrice(text) is { } stated)
        {
            // Prefer the volume that agrees with the litre price printed in the offer.
            var best = candidates.MinBy(c => Math.Abs(c.PricePerLitre - stated));
            if (best is not null && Math.Abs(best.PricePerLitre - stated) <= stated * StatedPriceTolerance)
                return best;
            return new UnitPrice(stated, null);
        }

        return candidates.FirstOrDefault();
    }

    /// <summary>Candidate volumes in order of preference when no litre price is printed.</summary>
    internal static IEnumerable<Volume> CandidateVolumes(TjekQuantity? quantity, string text)
    {
        // 1. Packs written in the text: "24 x 33 cl", "6 x 1,5 l", "24x25 cl".
        foreach (Match m in PackRegex().Matches(text))
            if (int.TryParse(m.Groups["n"].Value, out var n) && n > 0 && ToLitres(m.Groups["size"].Value, m.Groups["unit"].Value) is { } l)
                yield return new Volume(n, l);

        // 2. The structured quantity (size x pieces), then the size alone.
        if (quantity?.Size?.From is { } size && quantity.Unit?.Symbol is { } symbol &&
            ToLitres(size.ToString(CultureInfo.InvariantCulture), symbol) is { } unitLitres)
        {
            var pieces = (int)(quantity.Pieces?.From ?? 1);
            if (pieces > 1)
                yield return new Volume(pieces, unitLitres);
            yield return new Volume(1, unitLitres);
        }

        // 3. "20-pak" combined with a single size in the text, then single sizes alone.
        var singles = SingleRegex().Matches(text)
            .Select(m => ToLitres(m.Groups["size"].Value, m.Groups["unit"].Value))
            .OfType<decimal>()
            .ToList();
        foreach (Match m in PakRegex().Matches(text))
            if (int.TryParse(m.Groups["n"].Value, out var n) && n > 1)
                foreach (var l in singles)
                    yield return new Volume(n, l);
        foreach (var l in singles)
            yield return new Volume(1, l);
    }

    /// <summary>The first litre price printed in the text, e.g. "Pr. liter 7,45", "Literpris maks. 20,00", "1 l = 7,58 DKK".</summary>
    internal static decimal? FindStatedLitrePrice(string text)
    {
        var m = LitrePriceRegex().Match(text);
        return m.Success ? ParseNumber(m.Groups["price"].Value) : null;
    }

    private static decimal? ToLitres(string size, string unit)
    {
        if (ParseNumber(size) is not { } value || value <= 0)
            return null;

        return unit.ToLowerInvariant() switch
        {
            "cl" => value / 100m,
            // Nobody sells 33 ml colas: a value under 100 ml is a typo for cl.
            "ml" => value < 100 ? value / 100m : value / 1000m,
            "l" or "liter" or "ltr" => value,
            _ => null,
        };
    }

    private static decimal? ParseNumber(string s) =>
        decimal.TryParse(s.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d) ? d : null;

    private const string Size = @"(?<size>\d+(?:[.,]\d+)?)\s*(?<unit>cl|ml|liter|ltr|l)\b";

    // (?<![\d.,]) stops a match from starting in the middle of a number such as "0,33".
    [GeneratedRegex(@"(?<![\d.,])(?<n>\d{1,3})\s*[x×]\s*" + Size, RegexOptions.IgnoreCase)]
    private static partial Regex PackRegex();

    [GeneratedRegex(@"(?<![\d.,])(?<![x×]\s*)" + Size, RegexOptions.IgnoreCase)]
    private static partial Regex SingleRegex();

    [GeneratedRegex(@"(?<![\d.,])(?<n>\d{1,3})\s*-?\s*pak\b", RegexOptions.IgnoreCase)]
    private static partial Regex PakRegex();

    [GeneratedRegex(
        @"(?:literpris|pr\.?\s*(?:liter|ltr|l)\b\.?|1\s*l\s*=|liter\s*=)\s*(?:maks\.?|max\.?)?\s*(?:kr\.?)?\s*(?<price>\d+(?:[.,]\d+)?)",
        RegexOptions.IgnoreCase)]
    private static partial Regex LitrePriceRegex();
}
