using BilligCola.Notifications;
using BilligCola.Options;
using BilligCola.Pricing;
using BilligCola.Tjek;
using Microsoft.Extensions.Options;

namespace BilligCola;

/// <summary>Fetches today's offers, finds the cheapest per product and sends the notification.</summary>
public sealed class ReportService(
    IOfferSource source,
    CheapestFinder finder,
    INotifier notifier,
    IOptions<AppOptions> options,
    TimeProvider time,
    ILogger<ReportService> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        var o = options.Value;
        var now = time.GetUtcNow();
        var results = new List<ProductResult>();

        foreach (var product in o.GetProducts())
        {
            try
            {
                var offers = await source.SearchAsync(product, ct);
                var cheapest = finder.FindCheapest(product, offers, now);
                if (cheapest is null)
                    logger.LogInformation("{Product}: no current offers found", product);
                else
                    logger.LogInformation("{Product}: cheapest is {Dealer} at {Price} kr ({PerLitre:F2} kr/L)",
                        product, cheapest.Dealer, cheapest.Price, cheapest.UnitPrice.PricePerLitre);
                results.Add(new ProductResult(product, cheapest));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not fetch offers for {Product}", product);
                results.Add(new ProductResult(product, null, FetchFailed: true));
            }
        }

        if (results.All(r => r.FetchFailed))
        {
            logger.LogError("Fetching offers failed for every product; no notification sent");
            return;
        }

        var message = MessageFormatter.Format(results, o.GetTimeZone());
        await notifier.SendAsync(MessageFormatter.Title, message, ct);
    }
}
