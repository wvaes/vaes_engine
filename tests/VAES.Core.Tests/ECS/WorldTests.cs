using System;
using System.Collections.Generic;
using VAES.Core.Components;
using VAES.Core.ECS;
using Xunit;

namespace VAES.Core.Tests.ECS;

public class WorldTests
{
    [Fact]
    public void CreateEntity_ShouldGenerateUniqueIds()
    {
        World world = new();

        Entity first = world.CreateEntity();
        Entity second = world.CreateEntity();

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void AddComponent_ShouldStoreComponent()
    {
        World world = new();
        Entity entity = world.CreateEntity();
        Transform transform = new();

        world.AddComponent(entity, transform);

        Assert.Same(transform, world.GetComponent<Transform>(entity));
    }

    [Fact]
    public void HasComponent_ShouldReturnFalseForMissingComponent()
    {
        World world = new();
        Entity entity = world.CreateEntity();

        Assert.False(world.HasComponent<Transform>(entity));

        Assert.Throws<KeyNotFoundException>(
            () => world.GetComponent<Transform>(entity)
        );
    }

    [Fact]
    public void AddComponent_ShouldRejectDuplicateComponents()
    {
        World world = new();
        Entity entity = world.CreateEntity();

        world.AddComponent(entity, new Transform());

        Assert.Throws<ArgumentException>(
            () => world.AddComponent(entity, new Transform())
        );
    }

    [Fact]
    public void GetEntitiesWith_ShouldReturnMatchingEntities()
    {
        World world = new();

        Entity first = world.CreateEntity();
        Entity second = world.CreateEntity();
        Entity third = world.CreateEntity();

        world.AddComponent(first, new Transform());
        world.AddComponent(third, new Transform());

        IEnumerable<Entity> result =
            world.GetEntitiesWith<Transform>();

        Assert.Contains(first, result);
        Assert.DoesNotContain(second, result);
        Assert.Contains(third, result);
    }
}