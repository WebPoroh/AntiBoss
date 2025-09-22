using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using System.Drawing;
using System.Windows.Forms;

namespace AntiBoss.Agent.Services;

/// <summary>
/// Детектор зон курсора
/// </summary>
public class ZoneDetector : IZoneDetector
{
    private AppConfiguration _configuration = new();
    private readonly Dictionary<ZoneType, ZoneBounds> _zoneBounds = new();

    public ZoneType? DetectZone(CursorPosition position)
    {
        foreach (var zone in _zoneBounds.Values)
        {
            if (IsInZone(position, zone.ZoneType))
                return zone.ZoneType;
        }

        return null;
    }

    public ZoneBounds GetZoneBounds(ZoneType zoneType)
    {
        return _zoneBounds.TryGetValue(zoneType, out var bounds) ? bounds : new ZoneBounds();
    }

    public bool IsInZone(CursorPosition position, ZoneType zoneType)
    {
        if (!_zoneBounds.TryGetValue(zoneType, out var bounds))
            return false;

        return position.X >= bounds.Left && position.X <= bounds.Right &&
               position.Y >= bounds.Top && position.Y <= bounds.Bottom;
    }

    public void Initialize(AppConfiguration config)
    {
        _configuration = config;
        CalculateZoneBounds();
    }

    private void CalculateZoneBounds()
    {
        _zoneBounds.Clear();

        // Получаем размеры экрана
        var screenBounds = GetScreenBounds();
        var screenWidth = screenBounds.Width;
        var screenHeight = screenBounds.Height;

        // Размер зоны в пикселях
        var zoneWidth = (int)(screenWidth * _configuration.ZoneSizePct / 100.0);
        var zoneHeight = (int)(screenHeight * _configuration.ZoneSizePct / 100.0);

        // Центральные зоны (середины сторон)
        var centerZoneWidth = zoneWidth;
        var centerZoneHeight = zoneHeight;

        // Угловые зоны
        _zoneBounds[ZoneType.TL] = new ZoneBounds
        {
            ZoneType = ZoneType.TL,
            Left = 0,
            Top = 0,
            Right = zoneWidth,
            Bottom = zoneHeight
        };

        _zoneBounds[ZoneType.TR] = new ZoneBounds
        {
            ZoneType = ZoneType.TR,
            Left = screenWidth - zoneWidth,
            Top = 0,
            Right = screenWidth,
            Bottom = zoneHeight
        };

        _zoneBounds[ZoneType.BL] = new ZoneBounds
        {
            ZoneType = ZoneType.BL,
            Left = 0,
            Top = screenHeight - zoneHeight,
            Right = zoneWidth,
            Bottom = screenHeight
        };

        _zoneBounds[ZoneType.BR] = new ZoneBounds
        {
            ZoneType = ZoneType.BR,
            Left = screenWidth - zoneWidth,
            Top = screenHeight - zoneHeight,
            Right = screenWidth,
            Bottom = screenHeight
        };

        // Центральные зоны
        _zoneBounds[ZoneType.TM] = new ZoneBounds
        {
            ZoneType = ZoneType.TM,
            Left = (screenWidth - centerZoneWidth) / 2,
            Top = 0,
            Right = (screenWidth + centerZoneWidth) / 2,
            Bottom = centerZoneHeight
        };

        _zoneBounds[ZoneType.BM] = new ZoneBounds
        {
            ZoneType = ZoneType.BM,
            Left = (screenWidth - centerZoneWidth) / 2,
            Top = screenHeight - centerZoneHeight,
            Right = (screenWidth + centerZoneWidth) / 2,
            Bottom = screenHeight
        };

        _zoneBounds[ZoneType.ML] = new ZoneBounds
        {
            ZoneType = ZoneType.ML,
            Left = 0,
            Top = (screenHeight - centerZoneHeight) / 2,
            Right = centerZoneWidth,
            Bottom = (screenHeight + centerZoneHeight) / 2
        };

        _zoneBounds[ZoneType.MR] = new ZoneBounds
        {
            ZoneType = ZoneType.MR,
            Left = screenWidth - centerZoneWidth,
            Top = (screenHeight - centerZoneHeight) / 2,
            Right = screenWidth,
            Bottom = (screenHeight + centerZoneHeight) / 2
        };

        Serilog.Log.Information("Zone bounds calculated for screen {Width}x{Height}, zone size {Pct}%", 
            screenWidth, screenHeight, _configuration.ZoneSizePct);
    }

    private Rectangle GetScreenBounds()
    {
        if (_configuration.MultiMonitorMode == "all")
        {
            // Виртуальный рабочий стол (все мониторы)
            return SystemInformation.VirtualScreen;
        }
        else
        {
            // Только основной монитор
            return Screen.PrimaryScreen.Bounds;
        }
    }
}
