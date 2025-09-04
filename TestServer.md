# Test Server Example

Ha szeretnéd tesztelni a Windows Service-t, itt van egy egyszerű ASP.NET Core szerver példa, ami fogadja az eseményeket:

## Program.cs (Test Server)
```csharp
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapPost("/api/events", ([FromBody] EventData eventData) =>
{
    Console.WriteLine($"[{DateTime.Now}] Event received: {eventData.EventType}");
    Console.WriteLine($"Description: {eventData.Description}");
    Console.WriteLine($"Machine: {eventData.MachineName}, User: {eventData.UserName}");
    Console.WriteLine($"Process: {eventData.ProcessName}, Running: {eventData.IsProcessRunning}");
    Console.WriteLine("---");
    
    return Results.Ok(new { Status = "Event received successfully" });
});

app.Run("http://localhost:5000");

public record EventData(
    string EventType,
    string Description,
    DateTime Timestamp,
    string MachineName,
    string UserName,
    string ProcessName,
    bool IsProcessRunning
);
```

## Futtatás
```bash
dotnet new web -n TestServer
cd TestServer
# Másold be a fenti kódot Program.cs-be
dotnet run
```

A szerver a http://localhost:5000/api/events címen fogadja az eseményeket.

## Windows Service Telepítés és Tesztelés

### 1. Konfiguráció
Szerkeszd a `ProcessMonitorService/appsettings.json` fájlt:
```json
{
  "ServerUrl": "http://localhost:5000/api/events",
  "ProcessName": "notepad"
}
```

### 2. Service telepítése (Administrator PowerShell)
```powershell
.\ServiceInstaller.ps1 -Action Install
```

### 3. Tesztelés
1. Indítsd el a teszt szervert
2. Nyisd meg a Notepad-ot
3. Zárd be a Notepad-ot
4. Próbáld ki a laptop fedél lehajtását
5. Jelentkezz ki és vissza

A szerver konzolján látni fogod az érkező eseményeket.
