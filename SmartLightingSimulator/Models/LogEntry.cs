namespace SmartLightingSimulator.Models;

public class LogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public LogLevel Level { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }

    public override string ToString()
    {
        return $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] [{Level}] [{Category}] {Message}";
    }
}

public enum LogLevel
{
    Info,
    Warning,
    Error,
    RuleTriggered,
    ActionExecuted,
    SensorChanged
}
