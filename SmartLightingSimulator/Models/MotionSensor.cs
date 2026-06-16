namespace SmartLightingSimulator.Models;

public class MotionSensor : SensorBase
{
    private bool _isMotionDetected;

    public bool IsMotionDetected
    {
        get => _isMotionDetected;
        private set
        {
            if (SetField(ref _isMotionDetected, value))
            {
                Value = value ? 1 : 0;
            }
        }
    }

    public MotionSensor()
    {
        Id = Guid.NewGuid().ToString();
        Name = "人体传感器";
        Unit = "状态";
    }

    public override void UpdateFromEnvironment(SimulationEnvironment env)
    {
        IsMotionDetected = env.IsPersonPresent;
    }
}
