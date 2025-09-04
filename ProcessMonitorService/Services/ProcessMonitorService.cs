using System.ComponentModel;
using System.Management;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace ProcessMonitorService.Services;

public class ProcessMonitorService : BackgroundService
{
    private readonly ILogger<ProcessMonitorService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _serverUrl;
    private readonly string _processNameToMonitor;
    private readonly System.Threading.Timer _processCheckTimer;
    private readonly ManagementEventWatcher? _powerEventWatcher;
    private bool _isProcessRunning;

    public ProcessMonitorService(ILogger<ProcessMonitorService> logger, IConfiguration configuration, HttpClient httpClient)
    {
        _logger = logger;
        _httpClient = httpClient;
        _serverUrl = configuration["ServerUrl"] ?? "http://localhost:5000/api/events";
        _processNameToMonitor = configuration["ProcessName"] ?? "notepad";
        
        // Rendszer események figyelése
        RegisterSystemEvents();
        
        // Power management események figyelése (laptop fedél, hibernálás, stb.)
        _powerEventWatcher = SetupPowerEventWatcher();
        
        // Process ellenőrzés timer
        _processCheckTimer = new System.Threading.Timer(CheckProcess, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
    }

    private void RegisterSystemEvents()
    {
        try
        {
            // Windows session események
            SystemEvents.SessionEnding += OnSessionEnding;
            SystemEvents.SessionEnded += OnSessionEnded;
            
            // Power management események
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            
            _logger.LogInformation("System events registered successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register system events");
        }
    }

    private ManagementEventWatcher? SetupPowerEventWatcher()
    {
        try
        {
            var query = new WqlEventQuery("SELECT * FROM Win32_PowerManagementEvent");
            var watcher = new ManagementEventWatcher(query);
            watcher.EventArrived += OnPowerManagementEvent;
            watcher.Start();
            
            _logger.LogInformation("Power management event watcher started");
            return watcher;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to setup power event watcher");
            return null;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Process Monitor Service started");
        
        // Windows startup esemény küldése
        await SendEventToServer("WindowsStartup", "System started and service initialized");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(5000, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
        
        _logger.LogInformation("Process Monitor Service stopping");
    }

    private void CheckProcess(object? state)
    {
        try
        {
            var processes = System.Diagnostics.Process.GetProcessesByName(_processNameToMonitor);
            bool isCurrentlyRunning = processes.Length > 0;
            
            if (_isProcessRunning != isCurrentlyRunning)
            {
                _isProcessRunning = isCurrentlyRunning;
                
                if (_isProcessRunning)
                {
                    _logger.LogInformation($"Process {_processNameToMonitor} started");
                    _ = SendEventToServer("ProcessStarted", $"Process {_processNameToMonitor} has been started");
                }
                else
                {
                    _logger.LogInformation($"Process {_processNameToMonitor} stopped");
                    _ = SendEventToServer("ProcessStopped", $"Process {_processNameToMonitor} has been stopped");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking process status");
        }
    }

    private void OnSessionEnding(object sender, SessionEndingEventArgs e)
    {
        _logger.LogInformation($"Session ending: {e.Reason}");
        
        string reason = e.Reason switch
        {
            SessionEndReasons.Logoff => "User logout",
            SessionEndReasons.SystemShutdown => "System shutdown",
            _ => "Unknown reason"
        };
        
        _ = SendEventToServer("SessionEnding", $"Session ending due to: {reason}");
    }

    private void OnSessionEnded(object sender, SessionEndedEventArgs e)
    {
        _logger.LogInformation($"Session ended: {e.Reason}");
        
        string reason = e.Reason switch
        {
            SessionEndReasons.Logoff => "User logged out",
            SessionEndReasons.SystemShutdown => "System shut down",
            _ => "Unknown reason"
        };
        
        _ = SendEventToServer("SessionEnded", $"Session ended due to: {reason}");
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        _logger.LogInformation($"Power mode changed: {e.Mode}");
        
        string mode = e.Mode switch
        {
            PowerModes.Resume => "System resumed",
            PowerModes.Suspend => "System suspended (laptop lid closed or hibernate)",
            PowerModes.StatusChange => "Power status changed",
            _ => "Unknown power mode"
        };
        
        _ = SendEventToServer("PowerModeChanged", $"Power mode changed: {mode}");
    }

    private void OnPowerManagementEvent(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var eventType = e.NewEvent["EventType"]?.ToString();
            _logger.LogInformation($"Power management event: {eventType}");
            
            _ = SendEventToServer("PowerManagementEvent", $"Power management event occurred: {eventType}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling power management event");
        }
    }

    private async Task SendEventToServer(string eventType, string description)
    {
        try
        {
            var eventData = new
            {
                EventType = eventType,
                Description = description,
                Timestamp = DateTime.UtcNow,
                MachineName = Environment.MachineName,
                UserName = Environment.UserName,
                ProcessName = _processNameToMonitor,
                IsProcessRunning = _isProcessRunning
            };

            var json = JsonSerializer.Serialize(eventData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(_serverUrl, content);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation($"Event '{eventType}' sent successfully to server");
            }
            else
            {
                _logger.LogWarning($"Failed to send event '{eventType}' to server. Status: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error sending event '{eventType}' to server");
        }
    }

    public override void Dispose()
    {
        try
        {
            _processCheckTimer?.Dispose();
            _powerEventWatcher?.Stop();
            _powerEventWatcher?.Dispose();
            
            SystemEvents.SessionEnding -= OnSessionEnding;
            SystemEvents.SessionEnded -= OnSessionEnded;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            
            _httpClient?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during service disposal");
        }
        
        base.Dispose();
    }
}
