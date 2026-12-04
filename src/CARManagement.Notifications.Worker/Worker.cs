namespace CARManagement.Notifications.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly NotificationWorkerOptions _options;

    public Worker(
        ILogger<Worker> logger,
        Microsoft.Extensions.Options.IOptions<NotificationWorkerOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Notification outbox polling cycle started at {Time}",
                DateTimeOffset.UtcNow);

            await Task.Delay(
                TimeSpan.FromSeconds(_options.PollingIntervalSeconds),
                stoppingToken);
        }
    }
}
