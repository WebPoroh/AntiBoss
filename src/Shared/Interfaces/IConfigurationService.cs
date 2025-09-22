using AntiBoss.Shared.Models;

namespace AntiBoss.Shared.Interfaces;

/// <summary>
/// Интерфейс для работы с конфигурацией
/// </summary>
public interface IConfigurationService
{
    /// <summary>
    /// Загружает конфигурацию из INI файла
    /// </summary>
    Task<AppConfiguration> LoadConfigurationAsync();

    /// <summary>
    /// Сохраняет конфигурацию в INI файл
    /// </summary>
    Task SaveConfigurationAsync(AppConfiguration config);

    /// <summary>
    /// Получает конфигурацию зоны по типу
    /// </summary>
    ZoneConfiguration? GetZoneConfiguration(ZoneType zoneType);

    /// <summary>
    /// Проверяет, включена ли зона
    /// </summary>
    bool IsZoneEnabled(ZoneType zoneType);

    /// <summary>
    /// Получает команду для зоны
    /// </summary>
    string? GetZoneCommand(ZoneType zoneType);

    /// <summary>
    /// Подписывается на изменения конфигурации
    /// </summary>
    event EventHandler<AppConfiguration>? ConfigurationChanged;
}
