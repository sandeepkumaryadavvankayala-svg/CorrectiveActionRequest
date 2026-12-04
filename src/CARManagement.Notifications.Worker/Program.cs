using CARManagement.Notifications.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.Configure<NotificationWorkerOptions>(
    builder.Configuration.GetSection(NotificationWorkerOptions.SectionName));
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
