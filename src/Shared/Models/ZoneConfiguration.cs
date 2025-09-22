using System.Text.Json.Serialization;

namespace AntiBoss.Shared.Models;

/// <summary>
/// Конфигурация зоны курсора
/// </summary>
public class ZoneConfiguration
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = false;

    [JsonPropertyName("command")]
    public string Command { get; set; } = string.Empty;

    [JsonPropertyName("run_as")]
    public string RunAs { get; set; } = "service";

    [JsonPropertyName("hash")]
    public string? Hash { get; set; }

    [JsonPropertyName("hold_ms")]
    public int HoldMs { get; set; } = 600;

    [JsonPropertyName("cooldown_ms")]
    public int CooldownMs { get; set; } = 3000;
}

/// <summary>
/// Общая конфигурация приложения
/// </summary>
public class AppConfiguration
{
    [JsonPropertyName("hold_ms")]
    public int HoldMs { get; set; } = 600;

    [JsonPropertyName("cooldown_ms")]
    public int CooldownMs { get; set; } = 3000;

    [JsonPropertyName("zone_size_pct")]
    public int ZoneSizePct { get; set; } = 5;

    [JsonPropertyName("multiMonitorMode")]
    public string MultiMonitorMode { get; set; } = "all";

    [JsonPropertyName("log_dir")]
    public string LogDir { get; set; } = @"C:\ProgramData\AntiBoss\Logs";

    [JsonPropertyName("verify_hash")]
    public bool VerifyHash { get; set; } = true;

    [JsonPropertyName("allowed_paths")]
    public string AllowedPaths { get; set; } = string.Empty;

    [JsonPropertyName("auth_token")]
    public string AuthToken { get; set; } = string.Empty;

    [JsonPropertyName("zones")]
    public Dictionary<string, ZoneConfiguration> Zones { get; set; } = new();
}

/// <summary>
/// Типы зон курсора
/// </summary>
public enum ZoneType
{
    TL, // Top-Left
    TM, // Top-Middle  
    TR, // Top-Right
    ML, // Middle-Left
    MR, // Middle-Right
    BL, // Bottom-Left
    BM, // Bottom-Middle
    BR  // Bottom-Right
}
