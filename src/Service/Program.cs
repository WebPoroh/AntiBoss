using AntiBoss.Service.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace AntiBoss.Service;

public class Program
{
    public static async Task Main(string[] args)
    {
        // Настройка логирования
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), 
                "AntiBoss", "Logs", "service-.log"), 
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 10,
                fileSizeLimitBytes: 5 * 1024 * 1024)
            .CreateLogger();

        try
        {
            Log.Information("Starting AntiBoss Service");

            var host = CreateHostBuilder(args).Build();
            await host.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Service terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseWindowsService(options =>
            {
                options.ServiceName = "AntiBossService";
            })
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton<IConfigurationService, ConfigurationService>();
                services.AddSingleton<ICommandExecutor, CommandExecutor>();
                services.AddSingleton<INamedPipeService, NamedPipeService>();
                services.AddHostedService<AntiBossService>();
            });
}
