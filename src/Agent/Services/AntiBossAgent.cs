using AntiBoss.Agent.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace AntiBoss.Agent.Services;

/// <summary>
/// Основной агент AntiBoss
/// </summary>
public class AntiBossAgent : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private ICursorTracker? _cursorTracker;
    private IZoneDetector? _zoneDetector;
    private IConfigurationService? _configurationService;

    public AntiBossAgent(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            _configurationService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();
            _zoneDetector = scope.ServiceProvider.GetRequiredService<IZoneDetector>();
            _cursorTracker = scope.ServiceProvider.GetRequiredService<ICursorTracker>();

            // Загружаем конфигурацию
            var config = await _configurationService.LoadConfigurationAsync();
            
            // Инициализируем детектор зон
            _zoneDetector.Initialize(config);

            // Подписываемся на изменения конфигурации
            _configurationService.ConfigurationChanged += OnConfigurationChanged;

            // Запускаем трекинг курсора
            _cursorTracker.Start();

            Serilog.Log.Information("AntiBoss Agent started successfully");

            // Ждем отмены
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            Serilog.Log.Information("AntiBoss Agent stopping...");
        }
        catch (Exception ex)
        {
            Serilog.Log.Fatal(ex, "AntiBoss Agent failed to start");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_cursorTracker != null)
            {
                _cursorTracker.Stop();
            }

            if (_configurationService != null)
            {
                _configurationService.ConfigurationChanged -= OnConfigurationChanged;
            }

            Serilog.Log.Information("AntiBoss Agent stopped");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error stopping AntiBoss Agent");
        }
        finally
        {
            await base.StopAsync(cancellationToken);
        }
    }

    private void OnConfigurationChanged(object? sender, AppConfiguration newConfiguration)
    {
        try
        {
            Serilog.Log.Information("Configuration changed, updating zone detector");
            _zoneDetector?.Initialize(newConfiguration);
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error updating configuration");
        }
    }
}
