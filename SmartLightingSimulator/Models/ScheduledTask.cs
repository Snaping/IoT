namespace SmartLightingSimulator.Models;

public class ScheduledTask
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public TimeSpan TriggerTime { get; set; }
    public List<DayOfWeek> DaysOfWeek { get; set; } =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];
    public List<RuleAction> Actions { get; set; } = [];
    public bool IsEnabled { get; set; } = true;
    public int TriggerCount { get; set; }
    public DateTime LastTriggered { get; set; }

    public bool ShouldTrigger(DateTime currentTime, DateTime lastCheckTime)
    {
        if (!IsEnabled) return false;
        if (!DaysOfWeek.Contains(currentTime.DayOfWeek)) return false;

        var currentTimeOfDay = currentTime.TimeOfDay;
        var lastTimeOfDay = lastCheckTime.TimeOfDay;

        if (lastTimeOfDay < TriggerTime && currentTimeOfDay >= TriggerTime)
        {
            return true;
        }

        if (lastCheckTime.Date < currentTime.Date && TriggerTime <= currentTimeOfDay)
        {
            return true;
        }

        return false;
    }
}
