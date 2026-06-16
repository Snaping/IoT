using SmartLightingSimulator.Models;

namespace SmartLightingSimulator.Services;

public class EnergyManager
{
    private readonly List<Bulb> _bulbs;
    private readonly double _electricityRate = 0.6;
    private DateTime _startTime;

    public EnergyManager(List<Bulb> bulbs)
    {
        _bulbs = bulbs;
        _startTime = DateTime.Now;
    }

    public EnergyStats CalculateStats()
    {
        var stats = new EnergyStats
        {
            TotalPowerW = _bulbs.Sum(b => b.ActualPower),
            TotalRuntime = DateTime.Now - _startTime
        };

        foreach (var bulb in _bulbs)
        {
            var energyKWh = bulb.ActualPower * stats.TotalRuntime.TotalHours / 1000;
            stats.BulbPowerUsage[bulb.Id] = energyKWh;
        }

        stats.TotalEnergyKWh = stats.BulbPowerUsage.Values.Sum();
        stats.EstimatedCost = stats.TotalEnergyKWh * _electricityRate;

        return stats;
    }

    public void Reset()
    {
        _startTime = DateTime.Now;
    }
}
