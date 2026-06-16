namespace SmartLightingSimulator.Models;

public class LightSensor : SensorBase
{
    public LightSensor()
    {
        Id = Guid.NewGuid().ToString();
        Name = "光线传感器";
        Unit = "lux";
    }

    public override void UpdateFromEnvironment(SimulationEnvironment env)
    {
        Value = env.LightIntensity;
    }
}
