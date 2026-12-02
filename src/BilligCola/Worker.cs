using BilligCola.Options;
using BilligCola.Scheduling;
using Microsoft.Extensions.Options;

namespace BilligCola;

/// <summary>Runs the report once a day at the configured local time.</summary>
public sealed class Worker(ReportService report, IOptions<AppOptions> options, TimeProvider time, ILogger<Worker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        var notifyTime = o.GetNotifyTime();
        var timeZone = o.GetTimeZone();
        var (lat, lng, radius) = o.GetSearchArea();
        logger.LogInformation(
            "BilligCola started: products {Products}, notify at {Time} {TimeZone}, search area {Lat},{Lng} r={Radius} km{DryRun}",
            string.Join(", ", o.GetProducts()), notifyTime, timeZone.Id, lat, lng, radius, o.DryRun ? " (dry run)" : "");

        if (o.RunOnStartup)
            await RunSafelyAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = time.GetUtcNow();
            var next = DailyScheduler.NextRun(now, notifyTime, timeZone);
            logger.LogInformation("Next notification at {Next:yyyy-MM-dd HH:mm} ({TimeZone})",
                TimeZoneInfo.ConvertTime(next, timeZone), timeZone.Id);

            await Task.Delay(next - now, time, stoppingToken);
            await RunSafelyAsync(stoppingToken);
        }
    }

    private async Task RunSafelyAsync(CancellationToken ct)
    {
        try
        {
            await report.RunAsync(ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Daily report failed; will try again at the next scheduled time");
        }
    }
}
