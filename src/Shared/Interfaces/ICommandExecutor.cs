using AntiBoss.Shared.Models;

namespace AntiBoss.Shared.Interfaces;

/// <summary>
/// Интерфейс для выполнения команд
/// </summary>
public interface ICommandExecutor
{
    /// <summary>
    /// Выполняет команду для указанной зоны
    /// </summary>
    Task<CommandExecutionResult> ExecuteCommandAsync(ZoneType zoneType, string command, string? hash = null);

    /// <summary>
    /// Проверяет, разрешена ли команда для выполнения
    /// </summary>
    bool IsCommandAllowed(string command, string? hash = null);

    /// <summary>
    /// Получает хеш файла для проверки
    /// </summary>
    Task<string> GetFileHashAsync(string filePath);
}

/// <summary>
/// Результат выполнения команды
/// </summary>
public class CommandExecutionResult
{
    public bool Success { get; set; }
    public int ProcessId { get; set; }
    public int ExitCode { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}
