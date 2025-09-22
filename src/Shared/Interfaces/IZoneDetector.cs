using AntiBoss.Shared.Models;

namespace AntiBoss.Shared.Interfaces;

/// <summary>
/// Интерфейс для определения зон курсора
/// </summary>
public interface IZoneDetector
{
    /// <summary>
    /// Определяет, в какой зоне находится курсор
    /// </summary>
    ZoneType? DetectZone(CursorPosition position);

    /// <summary>
    /// Получает границы зоны
    /// </summary>
    ZoneBounds GetZoneBounds(ZoneType zoneType);

    /// <summary>
    /// Проверяет, находится ли курсор в указанной зоне
    /// </summary>
    bool IsInZone(CursorPosition position, ZoneType zoneType);

    /// <summary>
    /// Инициализирует детектор с конфигурацией
    /// </summary>
    void Initialize(AppConfiguration config);
}

/// <summary>
/// Границы зоны
/// </summary>
public class ZoneBounds
{
    public int Left { get; set; }
    public int Top { get; set; }
    public int Right { get; set; }
    public int Bottom { get; set; }
    public ZoneType ZoneType { get; set; }
}
