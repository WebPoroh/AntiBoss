using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace AntiBoss.Service.Services;

/// <summary>
/// Сервис для обмена сообщениями через Named Pipes
/// </summary>
public class NamedPipeService : INamedPipeService, IDisposable
{
    private readonly IConfigurationService _configurationService;
    private readonly ICommandExecutor _commandExecutor;
    private NamedPipeServerStream? _pipeServer;
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly string _pipeName;
    private bool _disposed = false;

    public NamedPipeService(IConfigurationService configurationService, ICommandExecutor commandExecutor)
    {
        _configurationService = configurationService;
        _commandExecutor = commandExecutor;
        _cancellationTokenSource = new CancellationTokenSource();
        _pipeName = "AntiBoss_" + Guid.NewGuid().ToString("N")[..8];
    }

    public async Task StartAsync()
    {
        try
        {
            _pipeServer = new NamedPipeServerStream(
                _pipeName,
                PipeDirection.InOut,
                1,
                PipeTransmissionMode.Message,
                PipeOptions.Asynchronous);

            Serilog.Log.Information("Named pipe server started: {PipeName}", _pipeName);

            while (!_cancellationTokenSource.Token.IsCancellationRequested)
            {
                try
                {
                    await _pipeServer.WaitForConnectionAsync(_cancellationTokenSource.Token);
                    Serilog.Log.Information("Client connected to named pipe");

                    // Обрабатываем сообщения от клиента
                    _ = Task.Run(() => HandleClientAsync(_pipeServer), _cancellationTokenSource.Token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Serilog.Log.Error(ex, "Error in named pipe server");
                    await Task.Delay(1000, _cancellationTokenSource.Token);
                }
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error starting named pipe server");
        }
    }

    public async Task StopAsync()
    {
        _cancellationTokenSource.Cancel();
        _pipeServer?.Disconnect();
        await Task.CompletedTask;
    }

    public string GetPipeName() => _pipeName;

    private async Task HandleClientAsync(NamedPipeServerStream pipeStream)
    {
        try
        {
            var buffer = new byte[4096];
            var messageBuilder = new StringBuilder();

            while (pipeStream.IsConnected && !_cancellationTokenSource.Token.IsCancellationRequested)
            {
                var bytesRead = await pipeStream.ReadAsync(buffer, 0, buffer.Length, _cancellationTokenSource.Token);
                
                if (bytesRead == 0)
                    break;

                var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                messageBuilder.Append(message);

                // Проверяем, есть ли полное сообщение
                var fullMessage = messageBuilder.ToString();
                if (fullMessage.Contains('\0') || fullMessage.EndsWith("}"))
                {
                    await ProcessMessageAsync(fullMessage.TrimEnd('\0'), pipeStream);
                    messageBuilder.Clear();
                }
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error handling client connection");
        }
        finally
        {
            try
            {
                pipeStream?.Disconnect();
            }
            catch { }
        }
    }

    private async Task ProcessMessageAsync(string message, NamedPipeServerStream pipeStream)
    {
        try
        {
            var triggerMessage = JsonSerializer.Deserialize<ZoneTriggerMessage>(message);
            if (triggerMessage == null)
            {
                await SendResponseAsync(pipeStream, new ServiceResponse 
                { 
                    Status = "error", 
                    Error = "Invalid message format" 
                });
                return;
            }

            // Проверяем токен аутентификации
            var config = await _configurationService.LoadConfigurationAsync();
            if (!string.IsNullOrEmpty(config.AuthToken) && 
                !triggerMessage.Token.Equals(config.AuthToken, StringComparison.Ordinal))
            {
                await SendResponseAsync(pipeStream, new ServiceResponse 
                { 
                    Status = "error", 
                    Error = "Authentication failed" 
                });
                return;
            }

            // Обрабатываем срабатывание зоны
            if (triggerMessage.Action == "zone_trigger")
            {
                if (Enum.TryParse<ZoneType>(triggerMessage.Zone, out var zoneType))
                {
                    var zoneConfig = _configurationService.GetZoneConfiguration(zoneType);
                    if (zoneConfig?.Enabled == true && !string.IsNullOrEmpty(zoneConfig.Command))
                    {
                        Serilog.Log.Information("Zone triggered: {Zone} at position ({X}, {Y})", 
                            triggerMessage.Zone, triggerMessage.Cursor[0], triggerMessage.Cursor[1]);

                        var result = await _commandExecutor.ExecuteCommandAsync(zoneType, zoneConfig.Command, zoneConfig.Hash);
                        
                        await SendResponseAsync(pipeStream, new ServiceResponse
                        {
                            Status = result.Success ? "ok" : "error",
                            ProcessId = result.ProcessId,
                            Error = result.ErrorMessage,
                            Message = result.Output
                        });
                    }
                    else
                    {
                        await SendResponseAsync(pipeStream, new ServiceResponse 
                        { 
                            Status = "ok", 
                            Message = "Zone disabled or no command configured" 
                        });
                    }
                }
                else
                {
                    await SendResponseAsync(pipeStream, new ServiceResponse 
                    { 
                        Status = "error", 
                        Error = "Invalid zone type" 
                    });
                }
            }
            else
            {
                await SendResponseAsync(pipeStream, new ServiceResponse 
                { 
                    Status = "error", 
                    Error = "Unknown action" 
                });
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error processing message: {Message}", message);
            await SendResponseAsync(pipeStream, new ServiceResponse 
            { 
                Status = "error", 
                Error = ex.Message 
            });
        }
    }

    private async Task SendResponseAsync(NamedPipeServerStream pipeStream, ServiceResponse response)
    {
        try
        {
            var json = JsonSerializer.Serialize(response);
            var bytes = Encoding.UTF8.GetBytes(json);
            await pipeStream.WriteAsync(bytes, 0, bytes.Length);
            await pipeStream.FlushAsync();
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error sending response");
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
            _pipeServer?.Dispose();
            _disposed = true;
        }
    }
}

/// <summary>
/// Интерфейс для работы с Named Pipes
/// </summary>
public interface INamedPipeService
{
    Task StartAsync();
    Task StopAsync();
    string GetPipeName();
}
