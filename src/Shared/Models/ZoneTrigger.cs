using System.Text.Json.Serialization;

namespace AntiBoss.Shared.Models;

/// <summary>
/// Сообщение о срабатывании зоны от агента к сервису
/// </summary>
public class ZoneTriggerMessage
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = string.Empty;

    [JsonPropertyName("action")]
    public string Action { get; set; } = "zone_trigger";

    [JsonPropertyName("zone")]
    public string Zone { get; set; } = string.Empty;

    [JsonPropertyName("cursor")]
    public int[] Cursor { get; set; } = new int[2];

    [JsonPropertyName("ts")]
    public long Timestamp { get; set; }

    [JsonPropertyName("session_id")]
    public int SessionId { get; set; }
}

/// <summary>
/// Ответ сервиса агенту
/// </summary>
public class ServiceResponse
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";

    [JsonPropertyName("pid")]
    public int? ProcessId { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }
}

/// <summary>
/// Позиция курсора
/// </summary>
public class CursorPosition
{
    public int X { get; set; }
    public int Y { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
