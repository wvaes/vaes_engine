using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class PatrolSystem
{
    public void Update(World world)
    {
        foreach (Entity entity in world.GetEntitiesWith<Patrol>())
        {
            if (world.HasComponent<Transform>(entity) && world.HasComponent<Velocity>(entity))
            {
                Transform transform = world.GetComponent<Transform>(entity);
                Velocity velocity = world.GetComponent<Velocity>(entity);
                Patrol patrol = world.GetComponent<Patrol>(entity);

                if (transform.Position.X >= patrol.MaxX)
                {
                    velocity.Linear = new Vector3(-patrol.Speed, 0, 0);
                }
                else if (transform.Position.X <= patrol.MinX)
                {
                    velocity.Linear = new Vector3(patrol.Speed, 0, 0);
                }
            }
        }
    }
}