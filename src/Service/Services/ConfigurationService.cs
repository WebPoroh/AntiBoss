using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using System.Text.Json;
using Serilog;

namespace AntiBoss.Service.Services;

/// <summary>
/// Сервис для работы с конфигурацией INI файлов
/// </summary>
public class ConfigurationService : IConfigurationService
{
    private readonly string _configPath;
    private AppConfiguration _configuration;
    private readonly FileSystemWatcher _watcher;

    public event EventHandler<AppConfiguration>? ConfigurationChanged;

    public ConfigurationService()
    {
        _configPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), 
            "AntiBoss", "config.ini");
        
        _configuration = new AppConfiguration();
        
        // Настройка наблюдения за изменениями файла
        var configDir = Path.GetDirectoryName(_configPath);
        if (!string.IsNullOrEmpty(configDir))
        {
            _watcher = new FileSystemWatcher(configDir, "config.ini");
            _watcher.Changed += OnConfigFileChanged;
            _watcher.EnableRaisingEvents = true;
        }
        else
        {
            _watcher = new FileSystemWatcher();
        }
    }

    public async Task<AppConfiguration> LoadConfigurationAsync()
    {
        try
        {
            if (File.Exists(_configPath))
            {
                var iniContent = await File.ReadAllTextAsync(_configPath);
                _configuration = ParseIniFile(iniContent);
            }
            else
            {
                // Создаем конфигурацию по умолчанию
                _configuration = CreateDefaultConfiguration();
                await SaveConfigurationAsync(_configuration);
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error loading configuration");
            _configuration = CreateDefaultConfiguration();
        }

        return _configuration;
    }

    public async Task SaveConfigurationAsync(AppConfiguration config)
    {
        try
        {
            var configDir = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(configDir) && !Directory.Exists(configDir))
            {
                Directory.CreateDirectory(configDir);
            }

            var iniContent = GenerateIniFile(config);
            await File.WriteAllTextAsync(_configPath, iniContent);
            _configuration = config;
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error saving configuration");
        }
    }

    public ZoneConfiguration? GetZoneConfiguration(ZoneType zoneType)
    {
        var zoneKey = zoneType.ToString();
        return _configuration.Zones.TryGetValue(zoneKey, out var config) ? config : null;
    }

    public bool IsZoneEnabled(ZoneType zoneType)
    {
        var config = GetZoneConfiguration(zoneType);
        return config?.Enabled ?? false;
    }

    public string? GetZoneCommand(ZoneType zoneType)
    {
        var config = GetZoneConfiguration(zoneType);
        return config?.Command;
    }

    private AppConfiguration ParseIniFile(string iniContent)
    {
        var config = new AppConfiguration();
        var lines = iniContent.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        
        string currentSection = "";
        ZoneConfiguration? currentZone = null;

        foreach (var line in lines)
        {
            var trimmedLine = line.Trim();
            if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("#") || trimmedLine.StartsWith(";"))
                continue;

            if (trimmedLine.StartsWith("[") && trimmedLine.EndsWith("]"))
            {
                currentSection = trimmedLine.Substring(1, trimmedLine.Length - 2);
                
                if (currentSection.StartsWith("Zone:"))
                {
                    var zoneName = currentSection.Substring(5);
                    if (Enum.TryParse<ZoneType>(zoneName, out var zoneType))
                    {
                        currentZone = new ZoneConfiguration();
                        config.Zones[zoneName] = currentZone;
                    }
                }
                else
                {
                    currentZone = null;
                }
            }
            else if (trimmedLine.Contains("="))
            {
                var parts = trimmedLine.Split('=', 2);
                var key = parts[0].Trim();
                var value = parts[1].Trim();

                switch (currentSection)
                {
                    case "General":
                        ParseGeneralSetting(config, key, value);
                        break;
                    case "Security":
                        ParseSecuritySetting(config, key, value);
                        break;
                    default:
                        if (currentSection.StartsWith("Zone:") && currentZone != null)
                        {
                            ParseZoneSetting(currentZone, key, value);
                        }
                        break;
                }
            }
        }

        return config;
    }

    private void ParseGeneralSetting(AppConfiguration config, string key, string value)
    {
        switch (key.ToLower())
        {
            case "hold_ms":
                if (int.TryParse(value, out var holdMs))
                    config.HoldMs = holdMs;
                break;
            case "cooldown_ms":
                if (int.TryParse(value, out var cooldownMs))
                    config.CooldownMs = cooldownMs;
                break;
            case "zone_size_pct":
                if (int.TryParse(value, out var zoneSizePct))
                    config.ZoneSizePct = zoneSizePct;
                break;
            case "multimonitormode":
                config.MultiMonitorMode = value;
                break;
            case "log_dir":
                config.LogDir = value;
                break;
            case "verify_hash":
                if (bool.TryParse(value, out var verifyHash))
                    config.VerifyHash = verifyHash;
                break;
            case "allowed_paths":
                config.AllowedPaths = value;
                break;
            case "auth_token":
                config.AuthToken = value;
                break;
        }
    }

    private void ParseSecuritySetting(AppConfiguration config, string key, string value)
    {
        // Дополнительные настройки безопасности можно добавить здесь
    }

    private void ParseZoneSetting(ZoneConfiguration zone, string key, string value)
    {
        switch (key.ToLower())
        {
            case "enabled":
                if (bool.TryParse(value, out var enabled))
                    zone.Enabled = enabled;
                break;
            case "command":
                zone.Command = value;
                break;
            case "run_as":
                zone.RunAs = value;
                break;
            case "hash":
                zone.Hash = value;
                break;
            case "hold_ms":
                if (int.TryParse(value, out var holdMs))
                    zone.HoldMs = holdMs;
                break;
            case "cooldown_ms":
                if (int.TryParse(value, out var cooldownMs))
                    zone.CooldownMs = cooldownMs;
                break;
        }
    }

    private string GenerateIniFile(AppConfiguration config)
    {
        var lines = new List<string>
        {
            "[General]",
            $"hold_ms = {config.HoldMs}",
            $"cooldown_ms = {config.CooldownMs}",
            $"zone_size_pct = {config.ZoneSizePct}",
            $"multiMonitorMode = {config.MultiMonitorMode}",
            $"log_dir = {config.LogDir}",
            $"verify_hash = {config.VerifyHash}",
            $"allowed_paths = {config.AllowedPaths}",
            $"auth_token = {config.AuthToken}",
            "",
            "[Security]",
            "allowed_users = S-1-5-32-544",
            "whitelist_mode = strict",
            ""
        };

        foreach (var zone in config.Zones)
        {
            lines.Add($"[Zone:{zone.Key}]");
            lines.Add($"enabled = {zone.Value.Enabled}");
            lines.Add($"command = {zone.Value.Command}");
            lines.Add($"run_as = {zone.Value.RunAs}");
            if (!string.IsNullOrEmpty(zone.Value.Hash))
                lines.Add($"hash = {zone.Value.Hash}");
            lines.Add($"hold_ms = {zone.Value.HoldMs}");
            lines.Add($"cooldown_ms = {zone.Value.CooldownMs}");
            lines.Add("");
        }

        return string.Join("\n", lines);
    }

    private AppConfiguration CreateDefaultConfiguration()
    {
        var config = new AppConfiguration();
        
        // Настройка зоны TR по умолчанию
        config.Zones["TR"] = new ZoneConfiguration
        {
            Enabled = true,
            Command = "taskkill /IM notepad.exe /F",
            RunAs = "service",
            HoldMs = 600,
            CooldownMs = 3000
        };

        return config;
    }

    private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
    {
        try
        {
            // Небольшая задержка для завершения записи файла
            Task.Delay(100).ContinueWith(async _ =>
            {
                var newConfig = await LoadConfigurationAsync();
                ConfigurationChanged?.Invoke(this, newConfig);
            });
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Error handling configuration change");
        }
    }

    public void Dispose()
    {
        _watcher?.Dispose();
    }
}
