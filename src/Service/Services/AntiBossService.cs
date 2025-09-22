using AntiBoss.Service.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace AntiBoss.Service.Services;

/// <summary>
/// Основной сервис AntiBoss
/// </summary>
public class AntiBossService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private INamedPipeService? _namedPipeService;
    private IConfigurationService? _configurationService;

    public AntiBossService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            _configurationService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();
            _namedPipeService = scope.ServiceProvider.GetRequiredService<INamedPipeService>();

            // Загружаем конфигурацию
            await _configurationService.LoadConfigurationAsync();

            // Подписываемся на изменения конфигурации
            _configurationService.ConfigurationChanged += OnConfigurationChanged;

            // Запускаем Named Pipe сервер
            await _namedPipeService.StartAsync();

            Serilog.Log.Information("AntiBoss Service started successfully");

            // Ждем отмены
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            Serilog.Log.Information("AntiBoss Service stopping...");
        }
        catch (Exception ex)
        {
            Serilog.Log.Fatal(ex, "AntiBoss Service failed to start");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_namedPipeService != null)
            {
                await _namedPipeService.StopAsync();
            }

            if (_configurationService != null)
            {
                _configurationService.ConfigurationChanged -= OnConfigurationChanged;
            }

            Serilog.Log.Information("AntiBoss Service stopped");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error stopping AntiBoss Service");
        }
        finally
        {
            await base.StopAsync(cancellationToken);
        }
    }

    private void OnConfigurationChanged(object? sender, AppConfiguration newConfiguration)
    {
        Serilog.Log.Information("Configuration changed, service will continue with new settings");
        // В реальном приложении здесь можно перезагрузить настройки
    }
}
