using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Serilog;

namespace AntiBoss.Agent.Services;

/// <summary>
/// Клиент для обмена сообщениями с сервисом через Named Pipes
/// </summary>
public class NamedPipeClient : INamedPipeClient, IDisposable
{
    private readonly IConfigurationService _configurationService;
    private readonly string _pipeName;
    private bool _disposed = false;

    public NamedPipeClient(IConfigurationService configurationService)
    {
        _configurationService = configurationService;
        _pipeName = "AntiBoss_" + GetServicePipeName();
    }

    public async Task<ServiceResponse?> SendZoneTriggerAsync(ZoneType zoneType, CursorPosition position)
    {
        try
        {
            var config = await _configurationService.LoadConfigurationAsync();
            
            var message = new ZoneTriggerMessage
            {
                Token = config.AuthToken,
                Action = "zone_trigger",
                Zone = zoneType.ToString(),
                Cursor = new[] { position.X, position.Y },
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                SessionId = Environment.ProcessId
            };

            using var pipeClient = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            
            await pipeClient.ConnectAsync(5000); // 5 секунд timeout
            
            var json = JsonSerializer.Serialize(message);
            var bytes = Encoding.UTF8.GetBytes(json);
            
            await pipeClient.WriteAsync(bytes, 0, bytes.Length);
            await pipeClient.FlushAsync();

            // Читаем ответ
            var responseBuffer = new byte[4096];
            var bytesRead = await pipeClient.ReadAsync(responseBuffer, 0, responseBuffer.Length);
            
            if (bytesRead > 0)
            {
                var responseJson = Encoding.UTF8.GetString(responseBuffer, 0, bytesRead);
                var response = JsonSerializer.Deserialize<ServiceResponse>(responseJson);
                return response;
            }
        }
        catch (TimeoutException)
        {
            Serilog.Log.Warning("Timeout connecting to service pipe");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error sending zone trigger to service");
        }

        return null;
    }

    private string GetServicePipeName()
    {
        // В реальном приложении здесь должен быть механизм обнаружения имени pipe сервиса
        // Пока используем фиксированное имя или читаем из конфигурации
        return "ServicePipe";
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }
}

/// <summary>
/// Интерфейс для клиента Named Pipes
/// </summary>
public interface INamedPipeClient : IDisposable
{
    Task<ServiceResponse?> SendZoneTriggerAsync(ZoneType zoneType, CursorPosition position);
}
