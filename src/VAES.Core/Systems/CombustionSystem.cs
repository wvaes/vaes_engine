using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class CombustionSystem
{
    private const float ExtinguishThreshold = 0.7f;
    private const float MoistureIgnitionPenalty = 300.0f;
    public void Update(World world, double deltaTime)
    {
        foreach (Entity entity in world.GetEntitiesWith<Combustible>())
        {
            if (world.HasComponent<Temperature>(entity))
            {
                Temperature temperature = world.GetComponent<Temperature>(entity);
                Combustible combustible = world.GetComponent<Combustible>(entity);
                float effectiveIgnitionTemperature = combustible.IgnitionTemperature;

                if (world.HasComponent<Moisture>(entity))
                {
                    Moisture moisture = world.GetComponent<Moisture>(entity);
                    effectiveIgnitionTemperature += moisture.Level * MoistureIgnitionPenalty;
                    if (moisture.Level >= ExtinguishThreshold)
                    {
                        combustible.IsBurning = false;
                        continue;
                    }
                }

                if (temperature.Celsius >= effectiveIgnitionTemperature && combustible.Fuel > 0 && !combustible.IsBurning)
                {
                    combustible.IsBurning = true;
                }
                
                if (combustible.IsBurning)
                { 
                    float temperatureIncrease = combustible.HeatGenerationRate * (float)deltaTime;
                    temperature.Celsius += temperatureIncrease;
                    float fuelConsumed = combustible.BurnRate * (float)deltaTime;
                    combustible.Fuel = MathF.Max(0.0f, combustible.Fuel - fuelConsumed);
                    
                    if (combustible.Fuel == 0)
                    {
                        combustible.IsBurning = false;
                    }
                }
            }
        }
    }
}