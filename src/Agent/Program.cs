using AntiBoss.Agent.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace AntiBoss.Agent;

public class Program
{
    public static async Task Main(string[] args)
    {
        // Настройка логирования
        var logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), 
            "AntiBoss", "Logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(logDir, "agent-.log"), 
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 10,
                fileSizeLimitBytes: 5 * 1024 * 1024)
            .CreateLogger();

        try
        {
            Log.Information("Starting AntiBoss Agent");

            var host = CreateHostBuilder(args).Build();
            await host.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Agent terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton<IConfigurationService, ConfigurationService>();
                services.AddSingleton<IZoneDetector, ZoneDetector>();
                services.AddSingleton<ICursorTracker, CursorTracker>();
                services.AddSingleton<INamedPipeClient, NamedPipeClient>();
                services.AddHostedService<AntiBossAgent>();
            });
}
