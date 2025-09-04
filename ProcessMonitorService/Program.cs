using ProcessMonitorService.Services;

var builder = Host.CreateApplicationBuilder(args);

// Windows Service támogatás hozzáadása
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "ProcessMonitorService";
});

// HTTP Client hozzáadása
builder.Services.AddHttpClient();

// Fő service hozzáadása
builder.Services.AddHostedService<ProcessMonitorService.Services.ProcessMonitorService>();

var host = builder.Build();
host.Run();
