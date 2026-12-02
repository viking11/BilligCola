namespace BilligCola.Notifications;

public interface INotifier
{
    Task SendAsync(string title, string message, CancellationToken ct);
}

/// <summary>Used when BilligCola:DryRun is true: writes the notification to the log instead of sending it.</summary>
public sealed class LogNotifier(ILogger<LogNotifier> logger) : INotifier
{
    public Task SendAsync(string title, string message, CancellationToken ct)
    {
        logger.LogInformation("[dry run] {Title}\n{Message}", title, message);
        return Task.CompletedTask;
    }
}
