# Windows Service telepítő szkript
# Futtatás: Administrator jogokkal futtasd ezt a szkriptet

param(
    [Parameter(Mandatory=$false)]
    [string]$Action = "Install"
)

$ServiceName = "ProcessMonitorService"
$ServiceDisplayName = "Process Monitor Service"
$ServiceDescription = "Monitors running processes and sends events to server on system state changes"
$BinPath = Join-Path (Get-Location) "ProcessMonitorService\bin\Release\net9.0-windows\ProcessMonitorService.exe"

function Install-Service {
    Write-Host "Installing service: $ServiceDisplayName"
    
    # Ellenőrizzük, hogy létezik-e már a service
    $existingService = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($existingService) {
        Write-Host "Service already exists. Stopping and removing..."
        Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
        sc.exe delete $ServiceName
        Start-Sleep -Seconds 2
    }
    
    # Service létrehozása
    New-Service -Name $ServiceName -BinaryPathName $BinPath -DisplayName $ServiceDisplayName -Description $ServiceDescription -StartupType Automatic
    
    # Service indítása
    Start-Service -Name $ServiceName
    
    Write-Host "Service installed and started successfully!"
    Write-Host "Service Status:"
    Get-Service -Name $ServiceName
}

function Uninstall-Service {
    Write-Host "Uninstalling service: $ServiceDisplayName"
    
    $existingService = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($existingService) {
        Stop-Service -Name $ServiceName -Force
        sc.exe delete $ServiceName
        Write-Host "Service uninstalled successfully!"
    } else {
        Write-Host "Service not found."
    }
}

function Start-ServiceCommand {
    Write-Host "Starting service: $ServiceDisplayName"
    Start-Service -Name $ServiceName
    Get-Service -Name $ServiceName
}

function Stop-ServiceCommand {
    Write-Host "Stopping service: $ServiceDisplayName"
    Stop-Service -Name $ServiceName -Force
    Get-Service -Name $ServiceName
}

# Ellenőrizzük az admin jogokat
if (-NOT ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator")) {
    Write-Error "Ez a szkript Administrator jogokat igényel. Kérlek futtasd újra Administrator módban."
    exit 1
}

switch ($Action.ToLower()) {
    "install" { Install-Service }
    "uninstall" { Uninstall-Service }
    "start" { Start-ServiceCommand }
    "stop" { Stop-ServiceCommand }
    default { 
        Write-Host "Használat: .\ServiceInstaller.ps1 -Action [Install|Uninstall|Start|Stop]"
        Write-Host "Alapértelmezett művelet: Install"
    }
}
