namespace BilligCola.Options;

/// <summary>Pushover credentials bound from the "Pushover" section (env vars: Pushover__AppToken etc.).</summary>
public sealed class PushoverOptions
{
    public const string SectionName = "Pushover";

    /// <summary>The application API token from https://pushover.net/apps.</summary>
    public string AppToken { get; set; } = "";

    /// <summary>The user (or group) key to deliver to.</summary>
    public string UserKey { get; set; } = "";

    /// <summary>Optional device name to target; all devices when empty.</summary>
    public string? Device { get; set; }
}
