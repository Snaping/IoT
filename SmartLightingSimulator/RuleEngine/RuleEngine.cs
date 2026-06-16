using SmartLightingSimulator.Models;

namespace SmartLightingSimulator.RuleEngine;

public class RuleEngine
{
    private readonly List<Rule> _rules = [];
    private readonly List<Bulb> _bulbs;
    private readonly List<SensorBase> _sensors;
    private readonly SimulationEnvironment _environment;
    private readonly Action<LogEntry> _logAction;

    public IReadOnlyList<Rule> Rules => _rules.AsReadOnly();

    public RuleEngine(List<Bulb> bulbs, List<SensorBase> sensors, SimulationEnvironment environment, Action<LogEntry> logAction)
    {
        _bulbs = bulbs;
        _sensors = sensors;
        _environment = environment;
        _logAction = logAction;
    }

    public void AddRule(Rule rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.ConditionExpression))
        {
            try
            {
                rule.CompiledCondition = ExpressionParser.Parse(rule.ConditionExpression);
                _rules.Add(rule);
                _logAction(new LogEntry
                {
                    Level = LogLevel.Info,
                    Category = "规则引擎",
                    Message = $"规则已添加: {rule.Name}",
                    Details = $"条件: {rule.ConditionExpression}"
                });
            }
            catch (Exception ex)
            {
                _logAction(new LogEntry
                {
                    Level = LogLevel.Error,
                    Category = "规则引擎",
                    Message = $"规则编译失败: {rule.Name}",
                    Details = ex.Message
                });
                throw;
            }
        }
    }

    public void RemoveRule(string ruleId)
    {
        var rule = _rules.FirstOrDefault(r => r.Id == ruleId);
        if (rule != null)
        {
            _rules.Remove(rule);
            _logAction(new LogEntry
            {
                Level = LogLevel.Info,
                Category = "规则引擎",
                Message = $"规则已移除: {rule.Name}"
            });
        }
    }

    public void UpdateRule(Rule updatedRule)
    {
        var index = _rules.FindIndex(r => r.Id == updatedRule.Id);
        if (index != -1)
        {
            try
            {
                updatedRule.CompiledCondition = ExpressionParser.Parse(updatedRule.ConditionExpression);
                _rules[index] = updatedRule;
                _logAction(new LogEntry
                {
                    Level = LogLevel.Info,
                    Category = "规则引擎",
                    Message = $"规则已更新: {updatedRule.Name}"
                });
            }
            catch (Exception ex)
            {
                _logAction(new LogEntry
                {
                    Level = LogLevel.Error,
                    Category = "规则引擎",
                    Message = $"规则更新失败: {updatedRule.Name}",
                    Details = ex.Message
                });
                throw;
            }
        }
    }

    public void EvaluateRules()
    {
        var context = BuildContext();

        foreach (var rule in _rules.Where(r => r.IsEnabled))
        {
            try
            {
                if (rule.CompiledCondition != null && rule.CompiledCondition(context))
                {
                    ExecuteRule(rule, context);
                }
            }
            catch (Exception ex)
            {
                _logAction(new LogEntry
                {
                    Level = LogLevel.Error,
                    Category = "规则引擎",
                    Message = $"规则执行错误: {rule.Name}",
                    Details = ex.Message
                });
            }
        }
    }

    private RuleContext BuildContext()
    {
        var sensorValues = new Dictionary<string, double>();
        foreach (var sensor in _sensors)
        {
            sensorValues[sensor.Name] = sensor.Value;
            sensorValues[sensor.Id] = sensor.Value;
        }

        var bulbStates = new Dictionary<string, BulbState>();
        foreach (var bulb in _bulbs)
        {
            bulbStates[bulb.Id] = bulb.GetState();
        }

        return new RuleContext
        {
            SensorValues = sensorValues,
            BulbStates = bulbStates,
            CurrentTime = _environment.SimulationTime,
            LightIntensity = _environment.LightIntensity,
            IsPersonPresent = _environment.IsPersonPresent
        };
    }

    private void ExecuteRule(Rule rule, RuleContext context)
    {
        rule.TriggerCount++;
        rule.LastTriggered = DateTime.Now;

        _logAction(new LogEntry
        {
            Level = LogLevel.RuleTriggered,
            Category = "规则触发",
            Message = $"规则触发: {rule.Name}",
            Details = $"条件: {rule.ConditionExpression}"
        });

        foreach (var action in rule.Actions)
        {
            ExecuteAction(action);
        }
    }

    public void ExecuteAction(RuleAction action)
    {
        var bulb = _bulbs.FirstOrDefault(b => b.Id == action.TargetDeviceId);
        if (bulb == null)
        {
            _logAction(new LogEntry
            {
                Level = LogLevel.Warning,
                Category = "动作执行",
                Message = $"设备未找到: {action.TargetDeviceId}"
            });
            return;
        }

        try
        {
            switch (action.ActionType.ToLower())
            {
                case "turnon":
                case "打开":
                    bulb.IsOn = true;
                    _logAction(new LogEntry
                    {
                        Level = LogLevel.ActionExecuted,
                        Category = "动作执行",
                        Message = $"{bulb.Name} 已打开"
                    });
                    break;
                case "turnoff":
                case "关闭":
                    bulb.IsOn = false;
                    _logAction(new LogEntry
                    {
                        Level = LogLevel.ActionExecuted,
                        Category = "动作执行",
                        Message = $"{bulb.Name} 已关闭"
                    });
                    break;
                case "toggle":
                case "切换":
                    bulb.IsOn = !bulb.IsOn;
                    _logAction(new LogEntry
                    {
                        Level = LogLevel.ActionExecuted,
                        Category = "动作执行",
                        Message = $"{bulb.Name} 已切换状态"
                    });
                    break;
                case "setbrightness":
                case "设置亮度":
                    if (action.Parameter != null)
                    {
                        var brightness = Convert.ToInt32(action.Parameter);
                        bulb.Brightness = brightness;
                        _logAction(new LogEntry
                        {
                            Level = LogLevel.ActionExecuted,
                            Category = "动作执行",
                            Message = $"{bulb.Name} 亮度设置为 {brightness}%"
                        });
                    }
                    break;
                case "setcolortemperature":
                case "设置色温":
                    if (action.Parameter != null)
                    {
                        var temp = Convert.ToInt32(action.Parameter);
                        bulb.ColorTemperature = temp;
                        _logAction(new LogEntry
                        {
                            Level = LogLevel.ActionExecuted,
                            Category = "动作执行",
                            Message = $"{bulb.Name} 色温设置为 {temp}K"
                        });
                    }
                    break;
                default:
                    _logAction(new LogEntry
                    {
                        Level = LogLevel.Warning,
                        Category = "动作执行",
                        Message = $"未知动作类型: {action.ActionType}"
                    });
                    break;
            }
        }
        catch (Exception ex)
        {
            _logAction(new LogEntry
            {
                Level = LogLevel.Error,
                Category = "动作执行",
                Message = $"执行动作失败",
                Details = ex.Message
            });
        }
    }

    public void RecompileAllRules()
    {
        foreach (var rule in _rules)
        {
            if (!string.IsNullOrWhiteSpace(rule.ConditionExpression))
            {
                try
                {
                    rule.CompiledCondition = ExpressionParser.Parse(rule.ConditionExpression);
                }
                catch (Exception ex)
                {
                    _logAction(new LogEntry
                    {
                        Level = LogLevel.Error,
                        Category = "规则引擎",
                        Message = $"规则重新编译失败: {rule.Name}",
                        Details = ex.Message
                    });
                }
            }
        }
    }

    public bool TestExpression(string expression, out string error)
    {
        try
        {
            ExpressionParser.Parse(expression);
            error = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
