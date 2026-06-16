using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SmartLightingSimulator.Models;

public class SimulationEnvironment : INotifyPropertyChanged
{
    private double _lightIntensity = 500;
    private DateTime _simulationTime = DateTime.Now;
    private bool _isPersonPresent;
    private double _timeSpeedMultiplier = 1;

    public double LightIntensity
    {
        get => _lightIntensity;
        set
        {
            var clamped = Math.Clamp(value, 0, 1000);
            if (SetField(ref _lightIntensity, clamped))
            {
                EnvironmentChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public DateTime SimulationTime
    {
        get => _simulationTime;
        private set
        {
            if (SetField(ref _simulationTime, value))
            {
                TimeChanged?.Invoke(this, value);
            }
        }
    }

    public bool IsPersonPresent
    {
        get => _isPersonPresent;
        set
        {
            if (SetField(ref _isPersonPresent, value))
            {
                EnvironmentChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public double TimeSpeedMultiplier
    {
        get => _timeSpeedMultiplier;
        set => SetField(ref _timeSpeedMultiplier, Math.Clamp(value, 0, 100));
    }

    public event EventHandler? EnvironmentChanged;
    public event EventHandler<DateTime>? TimeChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    private System.Timers.Timer? _timeTimer;

    public void StartSimulation()
    {
        _timeTimer = new System.Timers.Timer(1000);
        _timeTimer.Elapsed += (s, e) =>
        {
            if (TimeSpeedMultiplier > 0)
            {
                SimulationTime = SimulationTime.AddSeconds(TimeSpeedMultiplier);
            }
        };
        _timeTimer.Start();
    }

    public void StopSimulation()
    {
        _timeTimer?.Stop();
        _timeTimer?.Dispose();
    }

    public void SetTime(DateTime time)
    {
        SimulationTime = time;
    }

    public void TriggerPersonMovement()
    {
        IsPersonPresent = true;
        Task.Delay(5000).ContinueWith(_ => IsPersonPresent = false);
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
