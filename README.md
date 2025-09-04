# Windows Service Process Monitor

Ez a C# Windows Service monitorozza a futó programokat és különböző rendszer eseményeket, majd adatokat küld a szervernek.

## Funkciók

### 🔍 Process Monitoring
- Megfigyeli a konfigurált programot (alapértelmezetten `notepad`)
- Észleli a program indítását és leállítását
- 30 másodpercenként ellenőrzi a program státuszát

### 🖥️ System Event Detection
A service automatikusan észleli és jelenteni tudja a következő eseményeket:

1. **User Logout** - Felhasználó kijelentkezés
2. **System Shutdown** - Rendszer leállítás
3. **Laptop Lid Close** - Laptop fedél lehajtása (suspend/hibernate)
4. **Windows Startup** - Windows indításkor (service induláskor)
5. **Power Management Events** - Energiagazdálkodási események

### 📡 Server Communication
- HTTP POST kéréseket küld a konfigurált szerver endpoint-ra
- JSON formátumban küldi az esemény adatokat
- Tartalmazza a gép nevét, felhasználó nevét, időbélyeget

## Telepítés és Konfiguráció

### Előfeltételek
- .NET 9.0 Runtime
- Administrator jogosultságok a telepítéshez
- Windows operációs rendszer

### 1. Projekt Build
```powershell
cd ProcessMonitorService
dotnet build --configuration Release
```

### 2. Konfiguráció
Szerkeszd az `appsettings.json` fájlt:

```json
{
  "ServerUrl": "http://your-server.com/api/events",
  "ProcessName": "your-process-name"
}
```

- `ServerUrl`: A szerver endpoint URL-je, ahova az eseményeket küldi
- `ProcessName`: A monitorozandó program neve (pl. "notepad", "chrome", "myapp")

### 3. Service Telepítése
Administrator PowerShell-ben futtasd:

```powershell
.\ServiceInstaller.ps1 -Action Install
```

### 4. Service Kezelése
```powershell
# Service indítása
.\ServiceInstaller.ps1 -Action Start

# Service leállítása
.\ServiceInstaller.ps1 -Action Stop

# Service eltávolítása
.\ServiceInstaller.ps1 -Action Uninstall
```

## API Interface

A service a következő JSON struktúrát küldi a szervernek:

```json
{
  "EventType": "ProcessStarted|ProcessStopped|SessionEnding|SessionEnded|PowerModeChanged|WindowsStartup",
  "Description": "Esemény leírása",
  "Timestamp": "2025-09-04T10:30:00Z",
  "MachineName": "DESKTOP-XYZ",
  "UserName": "username",
  "ProcessName": "notepad",
  "IsProcessRunning": true
}
```

### Event Types
- `ProcessStarted` - A monitorozott program elindult
- `ProcessStopped` - A monitorozott program leállt
- `SessionEnding` - Session végződik (logout/shutdown)
- `SessionEnded` - Session véget ért
- `PowerModeChanged` - Energiagazdálkodási változás (suspend/resume)
- `WindowsStartup` - Windows indítás / service inicializálás

## Troubleshooting

### Service nem indul el
1. Ellenőrizd, hogy Administrator jogokkal telepítetted
2. Nézd meg a Windows Event Log-ot
3. Ellenőrizd, hogy a .NET 9.0 runtime telepítve van

### Események nem érkeznek meg a szerverre
1. Ellenőrizd a `ServerUrl` konfigurációt
2. Teszteld a hálózati kapcsolatot a szerver felé
3. Nézd meg a service log-jait

### Log fájlok helye
- Windows Event Viewer > Applications and Services Logs
- A service saját log bejegyzéseket ír

## Fejlesztési megjegyzések

### Kritikus események kezelése
A service speciálisan kezeli azokat az eseteket, amikor:
- A felhasználó csak lehajtja a laptop fedelét
- A felhasználó kijelentkezik Windows-ból
- A rendszer hibernálásba vagy alvó állapotba kerül

### Megbízhatóság
- A service automatikusan újraindítja magát hiba esetén
- Többszörös event listener-eket használ a biztonság érdekében
- Graceful shutdown támogatás

## Licensz
MIT License
