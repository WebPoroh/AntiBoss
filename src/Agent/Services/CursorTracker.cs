using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using System.Runtime.InteropServices;
using Serilog;

namespace AntiBoss.Agent.Services;

/// <summary>
/// Трекер позиции курсора
/// </summary>
public class CursorTracker : ICursorTracker, IDisposable
{
    private readonly IZoneDetector _zoneDetector;
    private readonly INamedPipeClient _namedPipeClient;
    private readonly IConfigurationService _configurationService;
    
    private Timer? _pollingTimer;
    private CursorPosition? _lastPosition;
    private DateTime _lastPositionTime = DateTime.MinValue;
    private readonly Dictionary<ZoneType, DateTime> _lastTriggerTimes = new();
    private readonly Dictionary<ZoneType, DateTime> _zoneEntryTimes = new();
    private bool _disposed = false;

    public event EventHandler<ZoneTriggeredEventArgs>? ZoneTriggered;

    public CursorTracker(IZoneDetector zoneDetector, INamedPipeClient namedPipeClient, IConfigurationService configurationService)
    {
        _zoneDetector = zoneDetector;
        _namedPipeClient = namedPipeClient;
        _configurationService = configurationService;
    }

    public void Start()
    {
        try
        {
            // Используем polling вместо хуков для совместимости
            _pollingTimer = new Timer(PollCursorPosition, null, TimeSpan.Zero, TimeSpan.FromMilliseconds(50));
            Serilog.Log.Information("Cursor tracking started");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error starting cursor tracking");
        }
    }

    public void Stop()
    {
        _pollingTimer?.Dispose();
        _pollingTimer = null;
        Serilog.Log.Information("Cursor tracking stopped");
    }

    private void PollCursorPosition(object? state)
    {
        try
        {
            var position = GetCursorPosition();
            if (position == null)
                return;

            var currentTime = DateTime.UtcNow;
            var currentZone = _zoneDetector.DetectZone(position);

            // Проверяем изменение зоны
            if (currentZone != null)
            {
                HandleZoneEntry(currentZone.Value, position, currentTime);
            }
            else
            {
                // Курсор вне всех зон - сбрасываем время входа
                foreach (var zone in _zoneEntryTimes.Keys.ToList())
                {
                    _zoneEntryTimes.Remove(zone);
                }
            }

            _lastPosition = position;
            _lastPositionTime = currentTime;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error polling cursor position");
        }
    }

    private void HandleZoneEntry(ZoneType zoneType, CursorPosition position, DateTime currentTime)
    {
        var config = _configurationService.GetZoneConfiguration(zoneType);
        if (config?.Enabled != true)
            return;

        // Проверяем cooldown
        if (_lastTriggerTimes.TryGetValue(zoneType, out var lastTriggerTime))
        {
            var cooldownMs = config.CooldownMs;
            if ((currentTime - lastTriggerTime).TotalMilliseconds < cooldownMs)
                return;
        }

        // Проверяем, когда курсор вошел в зону
        if (!_zoneEntryTimes.ContainsKey(zoneType))
        {
            _zoneEntryTimes[zoneType] = currentTime;
            Serilog.Log.Debug("Entered zone {Zone} at ({X}, {Y})", zoneType, position.X, position.Y);
            return;
        }

        // Проверяем, достаточно ли времени курсор находится в зоне
        var entryTime = _zoneEntryTimes[zoneType];
        var holdMs = config.HoldMs;
        
        if ((currentTime - entryTime).TotalMilliseconds >= holdMs)
        {
            // Срабатывание зоны
            TriggerZone(zoneType, position);
            _lastTriggerTimes[zoneType] = currentTime;
            _zoneEntryTimes.Remove(zoneType);
        }
    }

    private void TriggerZone(ZoneType zoneType, CursorPosition position)
    {
        try
        {
            Serilog.Log.Information("Zone triggered: {Zone} at ({X}, {Y})", zoneType, position.X, position.Y);

            // Отправляем событие через Named Pipe
            _ = Task.Run(async () =>
            {
                try
                {
                    var response = await _namedPipeClient.SendZoneTriggerAsync(zoneType, position);
                    if (response != null)
                    {
                        Serilog.Log.Information("Zone trigger response: {Status}, PID: {ProcessId}", 
                            response.Status, response.ProcessId);
                    }
                }
                catch (Exception ex)
                {
                    Serilog.Log.Error(ex, "Error sending zone trigger");
                }
            });

            // Вызываем локальное событие
            ZoneTriggered?.Invoke(this, new ZoneTriggeredEventArgs
            {
                ZoneType = zoneType,
                Position = position,
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error triggering zone {Zone}", zoneType);
        }
    }

    private CursorPosition? GetCursorPosition()
    {
        try
        {
            if (GetCursorPos(out var point))
            {
                return new CursorPosition
                {
                    X = point.X,
                    Y = point.Y,
                    Timestamp = DateTime.UtcNow
                };
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error getting cursor position");
        }

        return null;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point lpPoint);

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _disposed = true;
        }
    }
}

/// <summary>
/// Интерфейс для трекера курсора
/// </summary>
public interface ICursorTracker : IDisposable
{
    void Start();
    void Stop();
    event EventHandler<ZoneTriggeredEventArgs>? ZoneTriggered;
}

/// <summary>
/// Аргументы события срабатывания зоны
/// </summary>
public class ZoneTriggeredEventArgs : EventArgs
{
    public ZoneType ZoneType { get; set; }
    public CursorPosition Position { get; set; } = new();
    public DateTime Timestamp { get; set; }
}
