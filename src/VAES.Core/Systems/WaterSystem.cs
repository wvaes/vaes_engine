using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class WaterSystem
{
    public void Update(World world, BepuPhysicsSystem physicsSystem, double deltaTime)
    {
        foreach (Entity waterEntity in world.GetEntitiesWith<Water>())
        {
            Water water = world.GetComponent<Water>(waterEntity);

            foreach (Entity entity in physicsSystem.GetOverlappingEntities(world, waterEntity))
            {
                if (!world.HasComponent<Moisture>(entity))
                {
                    continue;
                }

                Moisture moisture = world.GetComponent<Moisture>(entity);
                moisture.Level = 1.0f;

                if (world.HasComponent<Combustible>(entity))
                {
                    Combustible combustible =
                        world.GetComponent<Combustible>(entity);

                    combustible.IsBurning = false;
                }

                if (world.HasComponent<Temperature>(entity))
                {
                    Temperature temperature =
                        world.GetComponent<Temperature>(entity);

                    float temperatureDifference =
                        water.WaterTemperature - temperature.Celsius;

                    temperature.Celsius += temperatureDifference
                                           * water.CoolingRate * (float)deltaTime;
                }
            }
        }
    }
}