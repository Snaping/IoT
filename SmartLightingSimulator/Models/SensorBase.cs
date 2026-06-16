namespace SmartLightingSimulator.Models;

public abstract class SensorBase : DeviceBase
{
    private double _value;
    private string _unit = string.Empty;
    private DateTime _lastUpdateTime;

    public double Value
    {
        get => _value;
        protected set
        {
            if (SetField(ref _value, value))
            {
                LastUpdateTime = DateTime.Now;
                ValueChanged?.Invoke(this, value);
            }
        }
    }

    public string Unit
    {
        get => _unit;
        protected set => SetField(ref _unit, value);
    }

    public DateTime LastUpdateTime
    {
        get => _lastUpdateTime;
        private set => SetField(ref _lastUpdateTime, value);
    }

    public event EventHandler<double>? ValueChanged;

    public abstract void UpdateFromEnvironment(SimulationEnvironment env);
}
