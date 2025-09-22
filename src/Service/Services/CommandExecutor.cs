using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace AntiBoss.Service.Services;

/// <summary>
/// Сервис для выполнения команд с повышенными правами
/// </summary>
public class CommandExecutor : ICommandExecutor
{
    private readonly IConfigurationService _configurationService;
    private readonly HashSet<string> _allowedPaths;
    private readonly Dictionary<string, string> _fileHashes;

    public CommandExecutor(IConfigurationService configurationService)
    {
        _configurationService = configurationService;
        _allowedPaths = new HashSet<string>();
        _fileHashes = new Dictionary<string, string>();
        
        LoadAllowedPaths();
    }

    public async Task<CommandExecutionResult> ExecuteCommandAsync(ZoneType zoneType, string command, string? hash = null)
    {
        var result = new CommandExecutionResult();

        try
        {
            if (string.IsNullOrEmpty(command))
            {
                result.ErrorMessage = "Command is empty";
                return result;
            }

            // Проверяем разрешения
            if (!IsCommandAllowed(command, hash))
            {
                result.ErrorMessage = "Command not allowed";
                return result;
            }

            // Парсим команду
            var (executable, arguments) = ParseCommand(command);

            // Проверяем хеш файла если требуется
            if (_configurationService.LoadConfigurationAsync().Result.VerifyHash && !string.IsNullOrEmpty(hash))
            {
                var actualHash = await GetFileHashAsync(executable);
                if (!actualHash.Equals(hash, StringComparison.OrdinalIgnoreCase))
                {
                    result.ErrorMessage = "File hash verification failed";
                    return result;
                }
            }

            // Выполняем команду
            var processInfo = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using var process = new Process { StartInfo = processInfo };
            
            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                    outputBuilder.AppendLine(e.Data);
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                    errorBuilder.AppendLine(e.Data);
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            result.Success = process.ExitCode == 0;
            result.ProcessId = process.Id;
            result.ExitCode = process.ExitCode;
            result.Output = outputBuilder.ToString();
            result.Error = errorBuilder.ToString();

            Serilog.Log.Information("Command executed: {Command}, PID: {ProcessId}, ExitCode: {ExitCode}", 
                command, process.Id, process.ExitCode);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            Serilog.Log.Error(ex, "Error executing command: {Command}", command);
        }

        return result;
    }

    public bool IsCommandAllowed(string command, string? hash = null)
    {
        try
        {
            var (executable, _) = ParseCommand(command);
            
            // Проверяем, что файл находится в разрешенных путях
            var fullPath = Path.GetFullPath(executable);
            
            foreach (var allowedPath in _allowedPaths)
            {
                if (fullPath.StartsWith(allowedPath, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            // Проверяем системные команды
            if (IsSystemCommand(executable))
                return true;

            return false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string> GetFileHashAsync(string filePath)
    {
        try
        {
            if (_fileHashes.TryGetValue(filePath, out var cachedHash))
                return cachedHash;

            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hashBytes = await sha256.ComputeHashAsync(stream);
            var hash = Convert.ToHexString(hashBytes).ToLowerInvariant();
            
            _fileHashes[filePath] = hash;
            return hash;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error computing hash for file: {FilePath}", filePath);
            return string.Empty;
        }
    }

    private (string executable, string arguments) ParseCommand(string command)
    {
        command = command.Trim();
        
        // Обработка PowerShell скриптов
        if (command.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase))
        {
            return ("powershell.exe", $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{command}\"");
        }

        // Обработка batch файлов
        if (command.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || 
            command.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase))
        {
            return ("cmd.exe", $"/c \"{command}\"");
        }

        // Обработка обычных команд
        var parts = command.Split(' ', 2);
        var executable = parts[0];
        var arguments = parts.Length > 1 ? parts[1] : string.Empty;

        return (executable, arguments);
    }

    private bool IsSystemCommand(string executable)
    {
        var systemCommands = new[]
        {
            "taskkill", "tasklist", "net", "ipconfig", "ping", "tracert",
            "nslookup", "arp", "route", "netstat", "telnet", "ftp"
        };

        var commandName = Path.GetFileNameWithoutExtension(executable).ToLowerInvariant();
        return systemCommands.Contains(commandName);
    }

    private void LoadAllowedPaths()
    {
        try
        {
            var config = _configurationService.LoadConfigurationAsync().Result;
            var allowedPathsString = config.AllowedPaths;
            
            if (!string.IsNullOrEmpty(allowedPathsString))
            {
                var paths = allowedPathsString.Split(';', StringSplitOptions.RemoveEmptyEntries);
                foreach (var path in paths)
                {
                    var trimmedPath = path.Trim();
                    if (!string.IsNullOrEmpty(trimmedPath))
                    {
                        _allowedPaths.Add(Path.GetFullPath(trimmedPath));
                    }
                }
            }

            // Добавляем системные пути по умолчанию
            _allowedPaths.Add(Path.GetFullPath(@"C:\Windows\System32"));
            _allowedPaths.Add(Path.GetFullPath(@"C:\Windows\SysWOW64"));
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error loading allowed paths");
        }
    }
}
