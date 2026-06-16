using Newtonsoft.Json;
using SmartLightingSimulator.Models;
using System.IO;

namespace SmartLightingSimulator.Services;

public class ConfigManager
{
    public static string ExportRules(IEnumerable<Rule> rules)
    {
        var settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        };
        return JsonConvert.SerializeObject(rules, settings);
    }

    public static string ExportAll(List<Bulb> bulbs, List<SensorBase> sensors, IEnumerable<Rule> rules, IEnumerable<Scene> scenes, IEnumerable<ScheduledTask> tasks)
    {
        var config = new FullConfig
        {
            Version = "1.0",
            ExportTime = DateTime.Now,
            Bulbs = bulbs,
            Sensors = sensors,
            Rules = rules.ToList(),
            Scenes = scenes.ToList(),
            ScheduledTasks = tasks.ToList()
        };

        var settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            TypeNameHandling = TypeNameHandling.Auto
        };
        return JsonConvert.SerializeObject(config, settings);
    }

    public static List<Rule> ImportRules(string json)
    {
        var settings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.Auto
        };
        var rules = JsonConvert.DeserializeObject<List<Rule>>(json, settings) ?? [];
        foreach (var rule in rules)
        {
            rule.CompiledCondition = null;
        }
        return rules;
    }

    public static FullConfig ImportAll(string json)
    {
        var settings = new JsonSerializerSettings
        {
            TypeNameHandling = TypeNameHandling.Auto
        };
        var config = JsonConvert.DeserializeObject<FullConfig>(json, settings) ?? new FullConfig();
        foreach (var rule in config.Rules)
        {
            rule.CompiledCondition = null;
        }
        return config;
    }

    public static void ExportToFile(string filePath, string content)
    {
        File.WriteAllText(filePath, content);
    }

    public static string ImportFromFile(string filePath)
    {
        return File.ReadAllText(filePath);
    }
}

public class FullConfig
{
    public string Version { get; set; } = "1.0";
    public DateTime ExportTime { get; set; }
    public List<Bulb> Bulbs { get; set; } = [];
    public List<SensorBase> Sensors { get; set; } = [];
    public List<Rule> Rules { get; set; } = [];
    public List<Scene> Scenes { get; set; } = [];
    public List<ScheduledTask> ScheduledTasks { get; set; } = [];
}
