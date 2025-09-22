# Пример PowerShell скрипта для сетевых настроек
# Этот скрипт проверяет и отображает сетевую конфигурацию

param(
    [string]$LogFile = "C:\ProgramData\AntiBoss\Logs\network.log"
)

# Функция для логирования
function Write-Log {
    param([string]$Message)
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $logEntry = "[$timestamp] $Message"
    Write-Host $logEntry
    Add-Content -Path $LogFile -Value $logEntry -ErrorAction SilentlyContinue
}

Write-Log "Starting network configuration check..."

try {
    # Получаем информацию о сетевых адаптерах
    Write-Log "Active network adapters:"
    $adapters = Get-NetAdapter | Where-Object {$_.Status -eq "Up"}
    
    foreach ($adapter in $adapters) {
        $info = "  - $($adapter.Name): $($adapter.InterfaceDescription) - $($adapter.LinkSpeed)"
        Write-Log $info
    }

    # Получаем IP конфигурацию
    Write-Log "IP Configuration:"
    $ipConfig = Get-NetIPConfiguration | Where-Object {$_.NetAdapter.Status -eq "Up"}
    
    foreach ($config in $ipConfig) {
        $info = "  - $($config.InterfaceAlias): $($config.IPv4Address.IPAddress)"
        Write-Log $info
    }

    # Проверяем подключение к интернету
    Write-Log "Testing internet connectivity..."
    $pingResult = Test-NetConnection -ComputerName "8.8.8.8" -InformationLevel Quiet
    if ($pingResult) {
        Write-Log "Internet connection: OK"
    } else {
        Write-Log "Internet connection: FAILED"
    }

    # Получаем информацию о DNS
    Write-Log "DNS Configuration:"
    $dnsServers = Get-DnsClientServerAddress | Where-Object {$_.AddressFamily -eq 2}
    foreach ($dns in $dnsServers) {
        $info = "  - $($dns.InterfaceAlias): $($dns.ServerAddresses -join ', ')"
        Write-Log $info
    }

} catch {
    Write-Log "Error: $($_.Exception.Message)"
}

Write-Log "Network configuration check completed."
