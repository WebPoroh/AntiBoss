# Скрипт установки AntiBoss
param(
    [string]$InstallPath = "C:\Program Files\AntiBoss",
    [string]$ConfigPath = "C:\ProgramData\AntiBoss",
    [switch]$Force
)

# Проверяем права администратора
if (-NOT ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator"))
{
    Write-Error "This script requires Administrator privileges. Please run as Administrator."
    exit 1
}

Write-Host "Installing AntiBoss..." -ForegroundColor Green

try
{
    # Создаем директории
    Write-Host "Creating directories..." -ForegroundColor Yellow
    New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
    New-Item -ItemType Directory -Path $ConfigPath -Force | Out-Null
    New-Item -ItemType Directory -Path "$ConfigPath\Logs" -Force | Out-Null
    New-Item -ItemType Directory -Path "$ConfigPath\scripts" -Force | Out-Null

    # Копируем файлы
    Write-Host "Copying application files..." -ForegroundColor Yellow
    $ServiceExe = Get-ChildItem -Path ".\src\Service\bin\Release\net8.0\win-x64\publish\AntiBoss.Service.exe" -ErrorAction SilentlyContinue
    $AgentExe = Get-ChildItem -Path ".\src\Agent\bin\Release\net8.0\win-x64\publish\AntiBoss.Agent.exe" -ErrorAction SilentlyContinue

    if (-not $ServiceExe -or -not $AgentExe)
    {
        Write-Host "Building application..." -ForegroundColor Yellow
        dotnet publish .\src\Service\AntiBoss.Service.csproj -c Release -r win-x64 --self-contained true -o .\src\Service\bin\Release\net8.0\win-x64\publish
        dotnet publish .\src\Agent\AntiBoss.Agent.csproj -c Release -r win-x64 --self-contained true -o .\src\Agent\bin\Release\net8.0\win-x64\publish
    }

    Copy-Item -Path ".\src\Service\bin\Release\net8.0\win-x64\publish\*" -Destination $InstallPath -Recurse -Force
    Copy-Item -Path ".\src\Agent\bin\Release\net8.0\win-x64\publish\*" -Destination $InstallPath -Recurse -Force

    # Создаем конфигурационный файл
    Write-Host "Creating configuration file..." -ForegroundColor Yellow
    $ConfigContent = @"
[General]
hold_ms = 600
cooldown_ms = 3000
zone_size_pct = 5
multiMonitorMode = all
log_dir = $ConfigPath\Logs
verify_hash = true
allowed_paths = $ConfigPath\scripts;C:\Windows\System32
auth_token = $(New-Guid).ToString().Replace('-', '')

[Security]
allowed_users = S-1-5-32-544
whitelist_mode = strict

[Zone:TR]
enabled = true
command = taskkill /IM notepad.exe /F
run_as = service
hold_ms = 600
cooldown_ms = 3000

[Zone:TL]
enabled = false
command = 
run_as = service

[Zone:BL]
enabled = false
command = 
run_as = service

[Zone:BR]
enabled = false
command = 
run_as = service

[Zone:TM]
enabled = false
command = 
run_as = service

[Zone:BM]
enabled = false
command = 
run_as = service

[Zone:ML]
enabled = false
command = 
run_as = service

[Zone:MR]
enabled = false
command = 
run_as = service
"@

    $ConfigContent | Out-File -FilePath "$ConfigPath\config.ini" -Encoding UTF8

    # Создаем примеры скриптов
    Write-Host "Creating example scripts..." -ForegroundColor Yellow
    
    # Скрипт для завершения приложений
    $KillAppScript = @"
@echo off
echo Killing applications...
taskkill /IM notepad.exe /F 2>nul
taskkill /IM calculator.exe /F 2>nul
echo Done.
"@
    $KillAppScript | Out-File -FilePath "$ConfigPath\scripts\kill_app.bat" -Encoding ASCII

    # PowerShell скрипт для сетевых настроек
    $NetConfigScript = @"
# Network configuration script
Write-Host "Checking network configuration..."
Get-NetAdapter | Where-Object {$_.Status -eq "Up"} | Select-Object Name, InterfaceDescription, LinkSpeed
Write-Host "Done."
"@
    $NetConfigScript | Out-File -FilePath "$ConfigPath\scripts\net_config.ps1" -Encoding UTF8

    # Устанавливаем Windows Service
    Write-Host "Installing Windows Service..." -ForegroundColor Yellow
    $ServiceName = "AntiBossService"
    $ServiceDisplayName = "AntiBoss Cursor Zones Service"
    $ServiceDescription = "Service for executing commands when cursor enters specified screen zones"

    # Удаляем существующий сервис если есть
    $ExistingService = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($ExistingService)
    {
        Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
        sc.exe delete $ServiceName
    }

    # Создаем новый сервис
    sc.exe create $ServiceName binPath= "$InstallPath\AntiBoss.Service.exe" start= auto DisplayName= $ServiceDisplayName
    sc.exe description $ServiceName $ServiceDescription

    # Настраиваем восстановление сервиса
    sc.exe failure $ServiceName reset= 86400 actions= restart/5000/restart/5000/restart/5000

    # Запускаем сервис
    Start-Service -Name $ServiceName
    Write-Host "Service installed and started successfully" -ForegroundColor Green

    # Создаем задачу в Task Scheduler для агента
    Write-Host "Creating Task Scheduler task for agent..." -ForegroundColor Yellow
    $TaskName = "AntiBossAgent"
    $TaskDescription = "AntiBoss Cursor Zones Agent - tracks cursor position and triggers zone events"

    # Удаляем существующую задачу если есть
    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false -ErrorAction SilentlyContinue

    # Создаем новую задачу
    $Action = New-ScheduledTaskAction -Execute "$InstallPath\AntiBoss.Agent.exe"
    $Trigger = New-ScheduledTaskTrigger -AtLogOn
    $Settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable
    $Principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest

    Register-ScheduledTask -TaskName $TaskName -Action $Action -Trigger $Trigger -Settings $Settings -Principal $Principal -Description $TaskDescription

    # Запускаем задачу
    Start-ScheduledTask -TaskName $TaskName
    Write-Host "Agent task created and started successfully" -ForegroundColor Green

    Write-Host "`nInstallation completed successfully!" -ForegroundColor Green
    Write-Host "Service: $ServiceName" -ForegroundColor Cyan
    Write-Host "Agent Task: $TaskName" -ForegroundColor Cyan
    Write-Host "Configuration: $ConfigPath\config.ini" -ForegroundColor Cyan
    Write-Host "Logs: $ConfigPath\Logs" -ForegroundColor Cyan
    Write-Host "`nTo uninstall, run: .\uninstall.ps1" -ForegroundColor Yellow
}
catch
{
    Write-Error "Installation failed: $($_.Exception.Message)"
    exit 1
}
