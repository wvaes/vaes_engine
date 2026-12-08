using VAES.Core.Components;
using VAES.Core.ECS;
namespace VAES.Core.Systems;

public class MovementSystem
{
    public void Update(World world, double deltaTime)
    {
        foreach (Entity entity in world.GetEntitiesWith<Velocity>())
        {
            if (world.HasComponent<RigidBody>(entity))
            {
                RigidBody rigidBody = world.GetComponent<RigidBody>(entity);
                if (rigidBody.IsStatic)
                {
                    continue;
                }
            }
            
            if (world.HasComponent<Transform>(entity))
            {
                Velocity velocity = world.GetComponent<Velocity>(entity);
                Transform transform = world.GetComponent<Transform>(entity);
                transform.Position += velocity.Linear * (float)deltaTime;
            }
        }
    }
}