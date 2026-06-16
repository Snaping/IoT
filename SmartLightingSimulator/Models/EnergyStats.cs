namespace SmartLightingSimulator.Models;

public class EnergyStats
{
    public double TotalPowerW { get; set; }
    public double TotalEnergyKWh { get; set; }
    public double EstimatedCost { get; set; }
    public Dictionary<string, double> BulbPowerUsage { get; set; } = [];
    public TimeSpan TotalRuntime { get; set; }
}
