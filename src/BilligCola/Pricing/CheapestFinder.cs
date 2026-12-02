using BilligCola.Options;
using BilligCola.Tjek;
using Microsoft.Extensions.Options;

namespace BilligCola.Pricing;

public sealed record PricedOffer(
    string Dealer,
    string Heading,
    decimal Price,
    UnitPrice UnitPrice,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidUntil);

public sealed class CheapestFinder(IOptions<AppOptions> options, ILogger<CheapestFinder> logger)
{
    /// <summary>The offer for <paramref name="product"/> with the lowest price per litre that is valid at <paramref name="now"/>.</summary>
    public PricedOffer? FindCheapest(string product, IEnumerable<TjekOffer> offers, DateTimeOffset now)
    {
        var o = options.Value;
        var excluded = o.GetExcludedDealers();
        PricedOffer? best = null;

        foreach (var offer in offers)
        {
            if (offer.Dealer?.Name is not { } dealer || offer.Pricing?.Price is not { } price ||
                offer.RunFrom is not { } from || offer.RunTill is not { } till)
                continue;
            if (from > now || till < now)
                continue;
            if (!IsDanishKroner(offer) || !IsDanishDealer(offer.Dealer) ||
                excluded.Any(x => dealer.Contains(x, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (!ProductMatcher.Matches(product, $"{offer.Heading} | {offer.Description}", o.IncludeVariants))
                continue;

            if (OfferNormalizer.Normalize(offer) is not { } unit)
            {
                logger.LogDebug("Skipping {Dealer} '{Heading}': volume unknown", dealer, offer.Heading);
                continue;
            }

            var candidate = new PricedOffer(dealer, offer.Heading ?? "", price, unit, from, till);
            if (best is null ||
                candidate.UnitPrice.PricePerLitre < best.UnitPrice.PricePerLitre ||
                (candidate.UnitPrice.PricePerLitre == best.UnitPrice.PricePerLitre && candidate.Price < best.Price))
                best = candidate;
        }

        return best;
    }

    private static bool IsDanishKroner(TjekOffer offer) =>
        offer.Pricing?.Currency is null || offer.Pricing.Currency.Equals("DKK", StringComparison.OrdinalIgnoreCase);

    // Dealers that also trade in another market (e.g. DE) are border shops or foreign chains.
    private static bool IsDanishDealer(TjekDealer dealer) =>
        (dealer.Country?.Id is null || dealer.Country.Id == "DK") &&
        (dealer.Markets ?? []).All(m => m.CountryCode is null || m.CountryCode == "DK");
}
