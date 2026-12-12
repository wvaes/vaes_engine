using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Systems;

namespace VAES.Core.Tests.Physics;

public class BepuPhysicsSystemTests
{
    [Fact]
    public void RegisterEntitiesRegistersOnlyValidColliders()
    {
        World world = new();
        using var physicsSystem = new BepuPhysicsSystem();

        Entity dynamicEntity = world.CreateEntity();
        world.AddComponent(dynamicEntity, new Transform());
        world.AddComponent(dynamicEntity, new RigidBody());
        world.AddComponent(dynamicEntity, new Velocity());
        world.AddComponent(dynamicEntity, new BoxCollider());

        Entity staticEntity = world.CreateEntity();
        world.AddComponent(staticEntity, new Transform());
        world.AddComponent(staticEntity, new BoxCollider());

        Entity triggerEntity = world.CreateEntity();
        world.AddComponent(triggerEntity, new Transform());
        world.AddComponent(triggerEntity, new BoxCollider() { IsTrigger = true });
        
        physicsSystem.RegisterEntities(world);
        Assert.Equal(1, physicsSystem.RegisteredDynamicBodyCount);
        Assert.Equal(1, physicsSystem.RegisteredStaticColliderCount);
    }

    [Fact]
    public void UpdateSynchronizesPositionAndVelocity()
    {
        World world = new();
        using var physicsSystem = new BepuPhysicsSystem();
        
        Entity entity = world.CreateEntity();
        world.AddComponent(entity, new Transform() { Position = new Vector3(0, 10, 0)});
        world.AddComponent(entity, new Velocity());
        world.AddComponent(entity, new RigidBody());
        world.AddComponent(entity, new BoxCollider());
        physicsSystem.RegisterEntities(world);


        const double deltaTime = 1.0 / 60.0;
        for (int i = 0; i < 60; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }

        Transform transform = world.GetComponent<Transform>(entity);
        Velocity velocity = world.GetComponent<Velocity>(entity);
        
        Assert.InRange(transform.Position.Y, 4.9f, 5.2f);
        Assert.InRange(velocity.Linear.Y, -9.82f, -9.80f);
    }
    
    [Fact]
    public void UpdatePreservesInitialHorizontalVelocity()
    {
        World world = new();
        using var physicsSystem = new BepuPhysicsSystem();
        
        Entity entity = world.CreateEntity();
        world.AddComponent(entity, new Transform() { Position = new Vector3(0, 10, 0)});
        world.AddComponent(entity, new Velocity() { Linear = new Vector3(5, 0, 0)});
        world.AddComponent(entity, new RigidBody());
        world.AddComponent(entity, new BoxCollider());
        physicsSystem.RegisterEntities(world);


        const double deltaTime = 1.0 / 60.0;
        for (int i = 0; i < 60; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }

        Transform transform = world.GetComponent<Transform>(entity);
        Velocity velocity = world.GetComponent<Velocity>(entity);
        
        Assert.InRange(transform.Position.X, 4.99f, 5.01f);
        Assert.InRange(transform.Position.Y, 4.9f, 5.2f);

        Assert.InRange(velocity.Linear.X, 4.99f, 5.01f);
        Assert.InRange(velocity.Linear.Y, -9.82f, -9.80f);
    }
    
    [Fact]
    public void SetHorizontalVelocityPreservesVerticalVelocity()
    {
        // Arrange
        World world = new();
        using var physicsSystem = new BepuPhysicsSystem();

        Entity entity = world.CreateEntity();

        world.AddComponent(entity, new Transform()
        {
            Position = new Vector3(0, 10, 0)
        });

        world.AddComponent(entity, new Velocity());
        world.AddComponent(entity, new RigidBody());
        world.AddComponent(entity, new BoxCollider());

        physicsSystem.RegisterEntities(world);

        const double deltaTime = 1.0 / 60.0;

        // Act: simulate half a second of free fall
        for (int i = 0; i < 30; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }

        // Apply horizontal movement
        physicsSystem.SetHorizontalVelocity(entity, new Vector3(5, 0, 0));

        // Simulate another half second
        for (int i = 0; i < 30; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }

        // Assert
        Transform transform = world.GetComponent<Transform>(entity);
        Velocity velocity = world.GetComponent<Velocity>(entity);

        Assert.InRange(transform.Position.X, 2.49f, 2.51f);
        Assert.InRange(transform.Position.Y, 4.9f, 5.2f);

        Assert.InRange(velocity.Linear.X, 4.99f, 5.01f);
        Assert.InRange(velocity.Linear.Y, -9.82f, -9.80f);
    }
    
    [Fact]
    public void UpdateSynchronizesRotationAndAngularVelocity()
    {
        // Arrange
        World world = new();
        using var physicsSystem = new BepuPhysicsSystem();

        Entity entity = world.CreateEntity();

        world.AddComponent(entity, new Transform()
        {
            Position = new Vector3(0, 10, 0)
        });

        world.AddComponent(entity, new Velocity()
        {
            Angular = new Vector3(0, MathF.PI / 2, 0)
        });

        world.AddComponent(entity, new RigidBody());
        world.AddComponent(entity, new BoxCollider());

        physicsSystem.RegisterEntities(world);

        const double deltaTime = 1.0 / 60.0;

        // Act
        for (int i = 0; i < 60; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }

        // Assert
        Transform transform = world.GetComponent<Transform>(entity);
        Velocity velocity = world.GetComponent<Velocity>(entity);

        Assert.InRange(transform.Rotation.X, -0.5f, 0.5f);
        Assert.InRange(transform.Rotation.Y, 89.5f, 90.5f);
        Assert.InRange(transform.Rotation.Z, -0.5f, 0.5f);

        Assert.InRange(velocity.Angular.Y, 1.56f, 1.58f);
    }
}