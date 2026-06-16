using SmartLightingSimulator.Models;
using SmartLightingSimulator.RuleEngine;

namespace SmartLightingSimulator.Services;

public class SceneManager
{
    private readonly List<Bulb> _bulbs;
    private readonly List<Scene> _scenes = [];
    private readonly Action<LogEntry> _logAction;

    public IReadOnlyList<Scene> Scenes => _scenes.AsReadOnly();

    public SceneManager(List<Bulb> bulbs, Action<LogEntry> logAction)
    {
        _bulbs = bulbs;
        _logAction = logAction;
        InitializeDefaultScenes();
    }

    private void InitializeDefaultScenes()
    {
        _scenes.AddRange(new[]
        {
            Scene.CreateMovieMode(_bulbs),
            Scene.CreateReadingMode(_bulbs),
            Scene.CreateSleepMode(_bulbs),
            Scene.CreatePartyMode(_bulbs)
        });
    }

    public void ApplyScene(string sceneId)
    {
        var scene = _scenes.FirstOrDefault(s => s.Id == sceneId);
        if (scene == null)
        {
            _logAction(new LogEntry
            {
                Level = LogLevel.Warning,
                Category = "场景管理",
                Message = $"场景未找到: {sceneId}"
            });
            return;
        }

        foreach (var (bulbId, state) in scene.BulbStates)
        {
            var bulb = _bulbs.FirstOrDefault(b => b.Id == bulbId);
            if (bulb != null)
            {
                bulb.ApplyState(state);
            }
        }

        _logAction(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "场景管理",
            Message = $"场景已应用: {scene.Name}"
        });
    }

    public void AddScene(Scene scene)
    {
        _scenes.Add(scene);
        _logAction(new LogEntry
        {
            Level = LogLevel.Info,
            Category = "场景管理",
            Message = $"场景已添加: {scene.Name}"
        });
    }

    public void RemoveScene(string sceneId)
    {
        var scene = _scenes.FirstOrDefault(s => s.Id == sceneId);
        if (scene != null)
        {
            _scenes.Remove(scene);
            _logAction(new LogEntry
            {
                Level = LogLevel.Info,
                Category = "场景管理",
                Message = $"场景已移除: {scene.Name}"
            });
        }
    }

    public void RefreshSceneStates()
    {
        foreach (var scene in _scenes)
        {
            foreach (var bulb in _bulbs)
            {
                if (!scene.BulbStates.ContainsKey(bulb.Id))
                {
                    scene.BulbStates[bulb.Id] = bulb.GetState();
                }
            }
        }
    }
}
