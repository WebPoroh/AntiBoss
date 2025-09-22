# Скрипт удаления AntiBoss
param(
    [string]$InstallPath = "C:\Program Files\AntiBoss",
    [string]$ConfigPath = "C:\ProgramData\AntiBoss",
    [switch]$KeepConfig
)

# Проверяем права администратора
if (-NOT ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator"))
{
    Write-Error "This script requires Administrator privileges. Please run as Administrator."
    exit 1
}

Write-Host "Uninstalling AntiBoss..." -ForegroundColor Red

try
{
    # Останавливаем и удаляем сервис
    Write-Host "Stopping and removing Windows Service..." -ForegroundColor Yellow
    $ServiceName = "AntiBossService"
    
    $Service = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($Service)
    {
        if ($Service.Status -eq "Running")
        {
            Stop-Service -Name $ServiceName -Force
            Write-Host "Service stopped" -ForegroundColor Green
        }
        
        sc.exe delete $ServiceName
        Write-Host "Service removed" -ForegroundColor Green
    }
    else
    {
        Write-Host "Service not found" -ForegroundColor Yellow
    }

    # Удаляем задачу из Task Scheduler
    Write-Host "Removing Task Scheduler task..." -ForegroundColor Yellow
    $TaskName = "AntiBossAgent"
    
    $Task = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
    if ($Task)
    {
        Stop-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
        Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false
        Write-Host "Agent task removed" -ForegroundColor Green
    }
    else
    {
        Write-Host "Agent task not found" -ForegroundColor Yellow
    }

    # Удаляем файлы приложения
    Write-Host "Removing application files..." -ForegroundColor Yellow
    if (Test-Path $InstallPath)
    {
        Remove-Item -Path $InstallPath -Recurse -Force
        Write-Host "Application files removed" -ForegroundColor Green
    }
    else
    {
        Write-Host "Application directory not found" -ForegroundColor Yellow
    }

    # Удаляем конфигурацию и логи (если не указано сохранить)
    if (-not $KeepConfig)
    {
        Write-Host "Removing configuration and logs..." -ForegroundColor Yellow
        if (Test-Path $ConfigPath)
        {
            Remove-Item -Path $ConfigPath -Recurse -Force
            Write-Host "Configuration and logs removed" -ForegroundColor Green
        }
        else
        {
            Write-Host "Configuration directory not found" -ForegroundColor Yellow
        }
    }
    else
    {
        Write-Host "Configuration and logs preserved" -ForegroundColor Yellow
    }

    Write-Host "`nUninstallation completed successfully!" -ForegroundColor Green
    
    if ($KeepConfig)
    {
        Write-Host "Configuration preserved at: $ConfigPath" -ForegroundColor Cyan
    }
}
catch
{
    Write-Error "Uninstallation failed: $($_.Exception.Message)"
    exit 1
}
