namespace SmartLightingSimulator.Models;

public class Scene
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public Dictionary<string, BulbState> BulbStates { get; set; } = [];

    public static Scene CreateMovieMode(IEnumerable<Bulb> bulbs)
    {
        var scene = new Scene
        {
            Name = "电影模式",
            Description = "营造影院氛围，灯光调暗",
            Icon = "🎬"
        };
        foreach (var bulb in bulbs)
        {
            scene.BulbStates[bulb.Id] = new BulbState
            {
                IsOn = true,
                Brightness = 20,
                ColorTemperature = 2700
            };
        }
        return scene;
    }

    public static Scene CreateReadingMode(IEnumerable<Bulb> bulbs)
    {
        var scene = new Scene
        {
            Name = "阅读模式",
            Description = "明亮柔和的阅读光线",
            Icon = "📚"
        };
        foreach (var bulb in bulbs)
        {
            scene.BulbStates[bulb.Id] = new BulbState
            {
                IsOn = true,
                Brightness = 80,
                ColorTemperature = 5000
            };
        }
        return scene;
    }

    public static Scene CreateSleepMode(IEnumerable<Bulb> bulbs)
    {
        var scene = new Scene
        {
            Name = "睡眠模式",
            Description = "关闭所有灯光",
            Icon = "😴"
        };
        foreach (var bulb in bulbs)
        {
            scene.BulbStates[bulb.Id] = new BulbState
            {
                IsOn = false,
                Brightness = 0,
                ColorTemperature = 2700
            };
        }
        return scene;
    }

    public static Scene CreatePartyMode(IEnumerable<Bulb> bulbs)
    {
        var scene = new Scene
        {
            Name = "派对模式",
            Description = "明亮欢快的氛围",
            Icon = "🎉"
        };
        foreach (var bulb in bulbs)
        {
            scene.BulbStates[bulb.Id] = new BulbState
            {
                IsOn = true,
                Brightness = 100,
                ColorTemperature = 6500
            };
        }
        return scene;
    }
}
