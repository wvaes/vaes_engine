using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class PhysicsSystem
{
    private readonly Vector3 _gravity = new(0, -9.81f, 0);

    public void Update(World world, double deltaTime)
    {
        foreach (Entity entity in world.GetEntitiesWith<RigidBody>())
        {
            if (world.HasComponent<Velocity>(entity))
            {
                Velocity velocity = world.GetComponent<Velocity>(entity);
                RigidBody rigidBody = world.GetComponent<RigidBody>(entity);
                if (rigidBody.UseGravity && ! rigidBody.IsStatic)
                {
                    velocity.Linear += _gravity * (float)deltaTime;
                }
            }
        }
    }
}