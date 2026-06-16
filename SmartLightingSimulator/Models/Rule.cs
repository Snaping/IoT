using Newtonsoft.Json;

namespace SmartLightingSimulator.Models;

public class Rule
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ConditionExpression { get; set; } = string.Empty;
    public List<RuleAction> Actions { get; set; } = [];
    public bool IsEnabled { get; set; } = true;
    public int TriggerCount { get; set; }
    public DateTime LastTriggered { get; set; }

    [JsonIgnore]
    public Func<RuleContext, bool>? CompiledCondition { get; set; }
}

public class RuleAction
{
    public string TargetDeviceId { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public object? Parameter { get; set; }
}

public class RuleContext
{
    public required Dictionary<string, double> SensorValues { get; set; }
    public required Dictionary<string, BulbState> BulbStates { get; set; }
    public required DateTime CurrentTime { get; set; }
    public double LightIntensity { get; set; }
    public bool IsPersonPresent { get; set; }
    public int Hour => CurrentTime.Hour;
    public int Minute => CurrentTime.Minute;
}
