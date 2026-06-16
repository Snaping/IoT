using SmartLightingSimulator.Models;
using RuleEngineNS = SmartLightingSimulator.RuleEngine;

namespace SmartLightingSimulator.Services;

public class ScheduleManager
{
    private readonly List<ScheduledTask> _tasks = [];
    private readonly RuleEngineNS.RuleEngine _ruleEngine;
    private readonly SimulationEnvironment _environment;
    private readonly Action<LogEntry> _logAction;
    private DateTime _lastCheckTime;

    public IReadOnlyList<ScheduledTask> Tasks => _tasks.AsReadOnly();

    public ScheduleManager(RuleEngineNS.RuleEngine ruleEngine, SimulationEnvironment environment, Action<LogEntry> logAction)
    {
        _ruleEngine = ruleEngine;
        _environment = environment;
        _logAction = logAction;
        _lastCheckTime = environment.SimulationTime;

        _environment.TimeChanged += OnTimeChanged;
    }

    private void OnTimeChanged(object? sender, DateTime currentTime)
    {
        CheckSchedules(currentTime);
    }

    public void CheckSchedules(DateTime currentTime)
    {
        foreach (var task in _tasks.Where(t => t.IsEnabled))
        {
            if (task.ShouldTrigger(currentTime, _lastCheckTime))
            {
                ExecuteTask(task);
            }
        }
        _lastCheckTime = currentTime;
    }

    private void ExecuteTask(ScheduledTask task)
    {
        task.TriggerCount++;
        task.LastTriggered = DateTime.Now;

        _logAction(new LogEntry
        {
            Level = LogLevel.RuleTriggered,
            Category = "定时任务",
            Message = $"定时任务触发: {task.Name}",
            Details = $"执行时间: {task.TriggerTime}"
        });

        foreach (var action in task.Actions)
        {
            _ruleEngine.ExecuteAction(action);
        }
    }

    public void AddTask(ScheduledTask task)
    {
        _tasks.Add(task);
        _logAction(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "定时任务",
            Message = $"定时任务已添加: {task.Name}",
            Details = $"执行时间: {task.TriggerTime}"
        });
    }

    public void RemoveTask(string taskId)
    {
        var task = _tasks.FirstOrDefault(t => t.Id == taskId);
        if (task != null)
        {
            _tasks.Remove(task);
            _logAction(new LogEntry
            {
                Level = LogLevel.Info,
                Category = "定时任务",
                Message = $"定时任务已移除: {task.Name}"
            });
        }
    }

    public void UpdateTask(ScheduledTask updatedTask)
    {
        var index = _tasks.FindIndex(t => t.Id == updatedTask.Id);
        if (index != -1)
        {
            _tasks[index] = updatedTask;
        }
    }
}
