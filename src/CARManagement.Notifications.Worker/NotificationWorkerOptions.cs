namespace CARManagement.Notifications.Worker;

public sealed class NotificationWorkerOptions
{
    public const string SectionName = "Notifications";
    public int PollingIntervalSeconds { get; set; } = 30;
    public int BatchSize { get; set; } = 50;
}
