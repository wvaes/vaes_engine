using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Systems;
using Xunit;

namespace VAES.Core.Tests.Systems;

public class MovementSystemTests
{
    [Fact]
    public void Update_ShouldMoveEntityAccordingToVelocity()
    {
        World world = new();
        MovementSystem system = new();

        Entity entity = world.CreateEntity();
        Transform transform = new();

        world.AddComponent(entity, transform);
        world.AddComponent(entity, new Velocity
        {
            Linear = new Vector3(5, 0, 0)
        });

        system.Update(world, 2.0);

        Assert.Equal(new Vector3(10, 0, 0), transform.Position);
    }

    [Fact]
    public void Update_ShouldRespectDeltaTime()
    {
        World world = new();
        MovementSystem system = new();

        Entity entity = world.CreateEntity();
        Transform transform = new();

        world.AddComponent(entity, transform);
        world.AddComponent(entity, new Velocity
        {
            Linear = new Vector3(4, 0, 0)
        });

        system.Update(world, 0.5);

        Assert.Equal(new Vector3(2, 0, 0), transform.Position);
    }

    [Fact]
    public void Update_ShouldSkipEntitiesWithMissingComponents()
    {
        World world = new();
        MovementSystem system = new();

        Entity stationary = world.CreateEntity();
        Transform transform = new();

        world.AddComponent(stationary, transform);

        Entity missingTransform = world.CreateEntity();

        world.AddComponent(missingTransform, new Velocity());

        system.Update(world, 1.0);

        Assert.Equal(Vector3.Zero, transform.Position);
    }
}