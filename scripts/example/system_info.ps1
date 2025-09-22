# Пример PowerShell скрипта для получения системной информации
# Этот скрипт собирает и отображает информацию о системе

param(
    [string]$LogFile = "C:\ProgramData\AntiBoss\Logs\system_info.log"
)

# Функция для логирования
function Write-Log {
    param([string]$Message)
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $logEntry = "[$timestamp] $Message"
    Write-Host $logEntry
    Add-Content -Path $LogFile -Value $logEntry -ErrorAction SilentlyContinue
}

Write-Log "Collecting system information..."

try {
    # Информация о системе
    Write-Log "=== System Information ==="
    $computerInfo = Get-ComputerInfo
    Write-Log "Computer Name: $($computerInfo.CsName)"
    Write-Log "OS: $($computerInfo.WindowsProductName)"
    Write-Log "OS Version: $($computerInfo.WindowsVersion)"
    Write-Log "Total Physical Memory: $([math]::Round($computerInfo.TotalPhysicalMemory / 1GB, 2)) GB"

    # Информация о процессоре
    Write-Log "=== Processor Information ==="
    $processor = Get-WmiObject -Class Win32_Processor
    Write-Log "Processor: $($processor.Name)"
    Write-Log "Cores: $($processor.NumberOfCores)"
    Write-Log "Logical Processors: $($processor.NumberOfLogicalProcessors)"

    # Информация о дисках
    Write-Log "=== Disk Information ==="
    $disks = Get-WmiObject -Class Win32_LogicalDisk | Where-Object {$_.DriveType -eq 3}
    foreach ($disk in $disks) {
        $freeSpace = [math]::Round($disk.FreeSpace / 1GB, 2)
        $totalSpace = [math]::Round($disk.Size / 1GB, 2)
        $usedSpace = $totalSpace - $freeSpace
        $percentUsed = [math]::Round(($usedSpace / $totalSpace) * 100, 1)
        
        Write-Log "Drive $($disk.DeviceID) - Total: ${totalSpace}GB, Free: ${freeSpace}GB, Used: ${percentUsed}%"
    }

    # Информация о запущенных процессах
    Write-Log "=== Top Processes by CPU ==="
    $topProcesses = Get-Process | Sort-Object CPU -Descending | Select-Object -First 5
    foreach ($process in $topProcesses) {
        Write-Log "  - $($process.ProcessName): $($process.CPU) CPU time"
    }

    # Информация о службах
    Write-Log "=== Service Status ==="
    $criticalServices = @("AntiBossService", "Spooler", "Themes", "AudioSrv")
    foreach ($serviceName in $criticalServices) {
        $service = Get-Service -Name $serviceName -ErrorAction SilentlyContinue
        if ($service) {
            Write-Log "  - $($service.Name): $($service.Status)"
        }
    }

    # Информация о сети
    Write-Log "=== Network Information ==="
    $networkAdapters = Get-NetAdapter | Where-Object {$_.Status -eq "Up"}
    Write-Log "Active Network Adapters: $($networkAdapters.Count)"
    
    foreach ($adapter in $networkAdapters) {
        Write-Log "  - $($adapter.Name): $($adapter.LinkSpeed)"
    }

    # Информация о пользователях
    Write-Log "=== User Information ==="
    $currentUser = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    Write-Log "Current User: $($currentUser.Name)"
    Write-Log "Authentication Type: $($currentUser.AuthenticationType)"

} catch {
    Write-Log "Error collecting system information: $($_.Exception.Message)"
}

Write-Log "System information collection completed."
