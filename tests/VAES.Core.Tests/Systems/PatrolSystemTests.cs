using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Systems;
using Xunit;

namespace VAES.Core.Tests.Systems;

public class PatrolSystemTests
{
    [Fact]
    public void Update_ShouldReverseAtMaximumBoundary()
    {
        World world = new();
        PatrolSystem system = new();

        Entity entity = world.CreateEntity();

        Velocity velocity = new()
        {
            Linear = new Vector3(5, 0, 0)
        };

        world.AddComponent(entity, new Transform
        {
            Position = new Vector3(7, 0, 0)
        });

        world.AddComponent(entity, velocity);
        world.AddComponent(entity, new Patrol()
        {
            MinX = -7f,
            MaxX = 7f,
            Speed = 5f
        });

        system.Update(world);

        Assert.Equal(new Vector3(-5, 0, 0), velocity.Linear);
    }

    [Fact]
    public void Update_ShouldReverseAtMinimumBoundary()
    {
        World world = new();
        PatrolSystem system = new();

        Entity entity = world.CreateEntity();

        Velocity velocity = new()
        {
            Linear = new Vector3(-5, 0, 0)
        };

        world.AddComponent(entity, new Transform
        {
            Position = new Vector3(-7, 0, 0)
        });

        world.AddComponent(entity, velocity);
        world.AddComponent(entity, new Patrol()
        {
            MinX = -7f,
            MaxX = 7f,
            Speed = 5f
        });

        system.Update(world);

        Assert.Equal(new Vector3(5, 0, 0), velocity.Linear);
    }

    [Fact]
    public void Update_ShouldMaintainVelocityBetweenBoundaries()
    {
        World world = new();
        PatrolSystem system = new();

        Entity entity = world.CreateEntity();

        Velocity velocity = new()
        {
            Linear = new Vector3(5, 0, 0)
        };

        world.AddComponent(entity, new Transform());
        world.AddComponent(entity, velocity);
        world.AddComponent(entity, new Patrol()
        {
            MinX = -7f,
            MaxX = 7f,
            Speed = 5f
        });

        system.Update(world);

        Assert.Equal(new Vector3(5, 0, 0), velocity.Linear);
    }

    [Fact]
    public void Update_ShouldSkipEntitiesWithMissingComponents()
    {
        World world = new();
        PatrolSystem system = new();

        Entity entity = world.CreateEntity();

        world.AddComponent(entity, new Patrol()
        {
            MinX = -7f,
            MaxX = 7f,
            Speed = 5f
        });

        Exception? exception = Record.Exception(
            () => system.Update(world)
        );

        Assert.Null(exception);
    }
}