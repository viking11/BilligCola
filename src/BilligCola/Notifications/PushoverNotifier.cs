using BilligCola.Options;
using Microsoft.Extensions.Options;

namespace BilligCola.Notifications;

/// <summary>Sends notifications through the Pushover API (https://pushover.net/api).</summary>
public sealed class PushoverNotifier(HttpClient http, IOptions<PushoverOptions> options, ILogger<PushoverNotifier> logger)
    : INotifier
{
    public const string BaseAddress = "https://api.pushover.net/";

    public async Task SendAsync(string title, string message, CancellationToken ct)
    {
        var o = options.Value;
        var form = new Dictionary<string, string>
        {
            ["token"] = o.AppToken,
            ["user"] = o.UserKey,
            ["title"] = title,
            ["message"] = message,
        };
        if (!string.IsNullOrWhiteSpace(o.Device))
            form["device"] = o.Device;

        using var response = await http.PostAsync("1/messages.json", new FormUrlEncodedContent(form), ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Pushover returned {(int)response.StatusCode}: {body}");
        }

        logger.LogInformation("Pushover notification sent");
    }
}
