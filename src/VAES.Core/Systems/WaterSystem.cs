using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class WaterSystem
{
    public void Update(World world, double deltaTime)
         {
             foreach (Entity waterEntity in world.GetEntitiesWith<Water>())
             {
                 Water water = world.GetComponent<Water>(waterEntity);
                 Transform waterTransform = world.GetComponent<Transform>(waterEntity);
                 BoxCollider waterCollider = world.GetComponent<BoxCollider>(waterEntity);
     
                 foreach (Entity entity in world.GetEntitiesWith<Moisture>())
                 {
                     if (entity.Id == waterEntity.Id)
                     {
                         continue;
                     }
     
                     if (!world.HasComponent<Transform>(entity) || !world.HasComponent<BoxCollider>(entity))
                     {
                         continue;
                     }
     
                     Transform transform = world.GetComponent<Transform>(entity);
                     BoxCollider collider = world.GetComponent<BoxCollider>(entity);
                     if (IsOverlapping(waterTransform, waterCollider, transform, collider))
                     {
                         Moisture moisture = world.GetComponent<Moisture>(entity);
                         moisture.Level = 1.0f;
     
                         if (world.HasComponent<Combustible>(entity))
                         {
                             Combustible combustible = world.GetComponent<Combustible>(entity);
                             combustible.IsBurning = false;
                         }
     
                         if (world.HasComponent<Temperature>(entity))
                         {
                             Temperature temperature = world.GetComponent<Temperature>(entity);
                             float temperatureDifference = water.WaterTemperature - temperature.Celsius;
                             float temperatureChange = temperatureDifference * water.CoolingRate * (float)deltaTime;
                             temperature.Celsius += temperatureChange;
                         }
                     }
                 }
             }
         }

    private bool IsOverlapping(Transform transformA, BoxCollider colliderA, Transform transformB, BoxCollider colliderB)
    {
        Vector3 distance = Vector3.Abs(transformA.Position - transformB.Position);
        Vector3 halfSize = (colliderA.Size + colliderB.Size) / 2.0f;
        return distance.X < halfSize.X 
               && distance.Y < halfSize.Y 
               && distance.Z < halfSize.Z;
    }
}