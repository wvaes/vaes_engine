using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class MoistureSystem
{
    public void Update(World world, double deltaTime)
    {
        foreach (Entity entity in world.GetEntitiesWith<Moisture>())
        {
            Moisture moisture = world.GetComponent<Moisture>(entity);
            float temperatureFactor = 1.0f;
            
            if (world.HasComponent<Temperature>(entity))
            {
                Temperature temperature = world.GetComponent<Temperature>(entity);
                temperatureFactor = 1.0f + (MathF.Max(0.0f, temperature.Celsius - 20.0f)) / 100.0f;
            }
            
            float moistureLoss = moisture.DryingRate * temperatureFactor * (float)deltaTime;
            moisture.Level = MathF.Max(0.0f, moisture.Level - moistureLoss);
        }
    }
}