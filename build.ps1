# Build script a Windows Service projekthez
# Futtatás: .\build.ps1

Write-Host "Building Windows Service Monitor..." -ForegroundColor Green

# Clean korábbi build eredmények
Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
dotnet clean "ProcessMonitorService\ProcessMonitorService.csproj"

# Restore csomagok
Write-Host "Restoring packages..." -ForegroundColor Yellow
dotnet restore "ProcessMonitorService\ProcessMonitorService.csproj"

# Build Release konfigurációban
Write-Host "Building Release configuration..." -ForegroundColor Yellow
dotnet build "ProcessMonitorService\ProcessMonitorService.csproj" --configuration Release --no-restore

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build successful!" -ForegroundColor Green
    Write-Host "Executable location: ProcessMonitorService\bin\Release\net9.0-windows\ProcessMonitorService.exe" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "1. Edit appsettings.json with your server URL and process name"
    Write-Host "2. Run: .\ServiceInstaller.ps1 -Action Install (as Administrator)"
    Write-Host "3. Check Windows Services to verify installation"
} else {
    Write-Host "Build failed!" -ForegroundColor Red
    exit 1
}
