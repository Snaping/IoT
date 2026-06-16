namespace SmartLightingSimulator.Models;

public class Bulb : DeviceBase
{
    private bool _isOn;
    private int _brightness = 50;
    private int _colorTemperature = 4000;
    private double _powerConsumption = 10;
    private DateTime _lastOnTime;
    private TimeSpan _totalOnTime;

    public bool IsOn
    {
        get => _isOn;
        set
        {
            if (SetField(ref _isOn, value))
            {
                if (value)
                {
                    _lastOnTime = DateTime.Now;
                }
                else
                {
                    TotalOnTime += DateTime.Now - _lastOnTime;
                }
                OnPropertyChanged(nameof(ActualPower));
            }
        }
    }

    public int Brightness
    {
        get => _brightness;
        set
        {
            var clamped = Math.Clamp(value, 0, 100);
            if (SetField(ref _brightness, clamped))
            {
                OnPropertyChanged(nameof(ActualPower));
            }
        }
    }

    public int ColorTemperature
    {
        get => _colorTemperature;
        set => SetField(ref _colorTemperature, Math.Clamp(value, 2700, 6500));
    }

    public double PowerConsumption
    {
        get => _powerConsumption;
        set => SetField(ref _powerConsumption, value);
    }

    public double ActualPower => IsOn ? PowerConsumption * (Brightness / 100.0) : 0;

    public TimeSpan TotalOnTime
    {
        get => _isOn ? _totalOnTime + (DateTime.Now - _lastOnTime) : _totalOnTime;
        private set => SetField(ref _totalOnTime, value);
    }

    public Bulb()
    {
        Id = Guid.NewGuid().ToString();
        Name = "灯泡";
    }

    public void ApplyState(BulbState state)
    {
        IsOn = state.IsOn;
        Brightness = state.Brightness;
        ColorTemperature = state.ColorTemperature;
    }

    public BulbState GetState()
    {
        return new BulbState
        {
            IsOn = IsOn,
            Brightness = Brightness,
            ColorTemperature = ColorTemperature
        };
    }
}

public class BulbState
{
    public bool IsOn { get; set; }
    public int Brightness { get; set; }
    public int ColorTemperature { get; set; }
}
