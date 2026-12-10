using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class TemperatureSystem
{
    private const float AmbientTemperature = 20.0f;
    private const float HeatTransferRate = 0.05f;
    private const float HeatTransferRadius = 5.0f;
    private const float EntityHeatTransferRate = 0.3f;

    public void Update(World world, double deltaTime)
    {
        foreach (Entity entity in world.GetEntitiesWith<Temperature>())
        {
            Temperature temperature = world.GetComponent<Temperature>(entity);
            float temperatureDifference = AmbientTemperature - temperature.Celsius;
            float temperatureChange = temperatureDifference * HeatTransferRate * (float)deltaTime;
            temperature.Celsius += temperatureChange;
        }
        TransferHeatBetweenEntities(world, deltaTime);
    }

    private void TransferHeatBetweenEntities(World world, double deltaTime)
    {
        List<Entity> entities = world.GetEntitiesWith<Temperature>().ToList();
        for (int i = 0; i < entities.Count; i++)
        {
            for (int j = i + 1; j < entities.Count; j++)
            {
                Entity entityA = entities[i];
                Entity entityB = entities[j];

                if (world.HasComponent<Transform>(entityA) && world.HasComponent<Transform>(entityB))
                {
                    Transform transformA = world.GetComponent<Transform>(entityA);
                    Transform transformB = world.GetComponent<Transform>(entityB);
                    float distance = Vector3.Distance(transformA.Position, transformB.Position);
                    if (distance > HeatTransferRadius)
                    {
                        continue;
                    }

                    Temperature temperatureA = world.GetComponent<Temperature>(entityA);
                    Temperature temperatureB = world.GetComponent<Temperature>(entityB);
                    float temperatureDifference = temperatureA.Celsius - temperatureB.Celsius;
                    float distanceFactor = 1.0f - distance / HeatTransferRadius;
                    float heatTransfer = temperatureDifference * EntityHeatTransferRate * distanceFactor * (float)deltaTime;
                    temperatureA.Celsius -= heatTransfer;
                    temperatureB.Celsius += heatTransfer;
                }
            }
        }
    }
}