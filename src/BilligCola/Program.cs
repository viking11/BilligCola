using System.Net.Http.Headers;
using BilligCola;
using BilligCola.Notifications;
using BilligCola.Options;
using BilligCola.Pricing;
using BilligCola.Tjek;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
});

builder.Services.AddOptions<AppOptions>().BindConfiguration(AppOptions.SectionName).ValidateOnStart();
builder.Services.AddOptions<PushoverOptions>().BindConfiguration(PushoverOptions.SectionName).ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<AppOptions>, AppOptionsValidator>();
builder.Services.AddSingleton<IValidateOptions<PushoverOptions>, PushoverOptionsValidator>();

var userAgent = new ProductInfoHeaderValue("BilligCola", typeof(Program).Assembly.GetName().Version?.ToString(2) ?? "1.0");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<IOfferSource, TjekClient>(c =>
{
    c.BaseAddress = new Uri(TjekClient.BaseAddress);
    c.Timeout = TimeSpan.FromSeconds(30);
    c.DefaultRequestHeaders.UserAgent.Add(userAgent);
});

if (builder.Configuration.GetValue<bool>($"{AppOptions.SectionName}:{nameof(AppOptions.DryRun)}"))
{
    builder.Services.AddSingleton<INotifier, LogNotifier>();
}
else
{
    builder.Services.AddHttpClient<INotifier, PushoverNotifier>(c =>
    {
        c.BaseAddress = new Uri(PushoverNotifier.BaseAddress);
        c.Timeout = TimeSpan.FromSeconds(30);
        c.DefaultRequestHeaders.UserAgent.Add(userAgent);
    });
}

builder.Services.AddSingleton<CheapestFinder>();
builder.Services.AddSingleton<ReportService>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

// Check the configuration up front so mistakes give a short message instead of a host stack trace.
var configErrors = new List<string>();
foreach (var read in new Action[]
         {
             () => _ = host.Services.GetRequiredService<IOptions<AppOptions>>().Value,
             () => _ = host.Services.GetRequiredService<IOptions<PushoverOptions>>().Value,
         })
{
    try { read(); }
    catch (OptionsValidationException ex) { configErrors.AddRange(ex.Failures); }
}

if (configErrors.Count > 0)
{
    Console.Error.WriteLine("BilligCola cannot start because of invalid configuration:");
    foreach (var error in configErrors.Distinct())
        Console.Error.WriteLine($"  - {error}");
    return 1;
}

host.Run();
return 0;
