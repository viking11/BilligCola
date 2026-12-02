using Microsoft.Extensions.Options;

namespace BilligCola.Options;

public sealed class AppOptionsValidator : IValidateOptions<AppOptions>
{
    public ValidateOptionsResult Validate(string? name, AppOptions o)
    {
        var errors = new List<string>();

        try { o.GetNotifyTime(); }
        catch (FormatException) { errors.Add($"BilligCola:NotifyTime '{o.NotifyTime}' must be a time like 12:00."); }

        try { o.GetTimeZone(); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        { errors.Add($"BilligCola:TimeZone '{o.TimeZone}' is not a known time zone (e.g. Europe/Copenhagen)."); }

        if (o.GetProducts().Count == 0)
            errors.Add("BilligCola:Products must list at least one product.");

        if (o.Latitude.HasValue != o.Longitude.HasValue)
            errors.Add("BilligCola:Latitude and BilligCola:Longitude must be set together.");
        if (o.Latitude is < -90 or > 90)
            errors.Add("BilligCola:Latitude must be between -90 and 90.");
        if (o.Longitude is < -180 or > 180)
            errors.Add("BilligCola:Longitude must be between -180 and 180.");
        if (o.RadiusKm is <= 0)
            errors.Add("BilligCola:RadiusKm must be greater than 0.");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}

public sealed class PushoverOptionsValidator(IOptions<AppOptions> app) : IValidateOptions<PushoverOptions>
{
    public ValidateOptionsResult Validate(string? name, PushoverOptions o)
    {
        if (app.Value.DryRun)
            return ValidateOptionsResult.Success;

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(o.AppToken))
            errors.Add("Pushover:AppToken is required (or set BilligCola:DryRun=true).");
        if (string.IsNullOrWhiteSpace(o.UserKey))
            errors.Add("Pushover:UserKey is required (or set BilligCola:DryRun=true).");
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
