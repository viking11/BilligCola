using System.Globalization;

namespace BilligCola.Options;

/// <summary>Settings bound from the "BilligCola" section (env vars: BilligCola__NotifyTime etc.).</summary>
public sealed class AppOptions
{
    public const string SectionName = "BilligCola";

    public const string DefaultExcludedDealers =
        "BorderShop,Calle,Fleggaard,Scandinavian Park,Nielsen Scan-Shop,Poetzsch,Grenzmarkt,fakta Tyskland,Travel Shop,CITTI";

    // Centre of Denmark; a 350 km radius covers the whole country including Bornholm.
    public const double DenmarkLatitude = 56.0;
    public const double DenmarkLongitude = 10.5;
    public const double DenmarkRadiusKm = 350;
    public const double DefaultLocalRadiusKm = 20;

    /// <summary>Local time of day to send the notification, "HH:mm".</summary>
    public string NotifyTime { get; set; } = "12:00";

    /// <summary>IANA time zone the notify time is interpreted in.</summary>
    public string TimeZone { get; set; } = "Europe/Copenhagen";

    /// <summary>Comma-separated product names to search for.</summary>
    public string Products { get; set; } = "Pepsi Max,Coca-Cola";

    /// <summary>Optional search centre. When unset, all of Denmark is searched.</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    /// <summary>Search radius in km. Defaults to 20 km with a custom location, otherwise all of Denmark.</summary>
    public double? RadiusKm { get; set; }

    /// <summary>Comma-separated dealer name fragments to ignore (border shops by default).</summary>
    public string ExcludedDealers { get; set; } = DefaultExcludedDealers;

    /// <summary>Include flavour variants such as Zero, Cherry and Lime.</summary>
    public bool IncludeVariants { get; set; }

    /// <summary>Send one notification immediately at start-up (useful for testing a setup).</summary>
    public bool RunOnStartup { get; set; }

    /// <summary>Log the notification instead of sending it; Pushover keys are not required.</summary>
    public bool DryRun { get; set; }

    public IReadOnlyList<string> GetProducts() => SplitList(Products);

    public IReadOnlyList<string> GetExcludedDealers() => SplitList(ExcludedDealers);

    public TimeOnly GetNotifyTime() =>
        TimeOnly.ParseExact(NotifyTime.Trim(), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture);

    public TimeZoneInfo GetTimeZone() => TimeZoneInfo.FindSystemTimeZoneById(TimeZone);

    public (double Latitude, double Longitude, double RadiusKm) GetSearchArea() =>
        Latitude is { } lat && Longitude is { } lng
            ? (lat, lng, RadiusKm ?? DefaultLocalRadiusKm)
            : (DenmarkLatitude, DenmarkLongitude, RadiusKm ?? DenmarkRadiusKm);

    private static string[] SplitList(string? value) =>
        (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
