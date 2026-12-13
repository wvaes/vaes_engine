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
        
        for (int i = 0; i < 30; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }
        
        physicsSystem.SetHorizontalVelocity(entity, new Vector3(5, 0, 0));
        
        for (int i = 0; i < 30; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }
        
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
        
        for (int i = 0; i < 60; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }
        
        Transform transform = world.GetComponent<Transform>(entity);
        Velocity velocity = world.GetComponent<Velocity>(entity);

        Assert.InRange(transform.Rotation.X, -0.5f, 0.5f);
        Assert.InRange(transform.Rotation.Y, 89.5f, 90.5f);
        Assert.InRange(transform.Rotation.Z, -0.5f, 0.5f);

        Assert.InRange(velocity.Angular.Y, 1.56f, 1.58f);
    }
    
    [Fact]
    public void UpdateRespectsPerEntityGravity()
    {
        World world = new();
        using var physicsSystem = new BepuPhysicsSystem();

        Entity gravityEntity = world.CreateEntity();

        world.AddComponent(gravityEntity, new Transform()
        {
            Position = new Vector3(0, 10, 0)
        });

        world.AddComponent(gravityEntity, new Velocity());
        world.AddComponent(gravityEntity, new BoxCollider());
        world.AddComponent(gravityEntity, new RigidBody()
        {
            UseGravity = true
        });

        Entity noGravityEntity = world.CreateEntity();

        world.AddComponent(noGravityEntity, new Transform()
        {
            Position = new Vector3(5, 10, 0)
        });

        world.AddComponent(noGravityEntity, new Velocity());
        world.AddComponent(noGravityEntity, new BoxCollider());
        world.AddComponent(noGravityEntity, new RigidBody()
        {
            UseGravity = false
        });

        physicsSystem.RegisterEntities(world);

        const double deltaTime = 1.0 / 60.0;
        
        for (int i = 0; i < 60; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }
        
        Transform gravityTransform = world.GetComponent<Transform>(gravityEntity);
        Velocity gravityVelocity = world.GetComponent<Velocity>(gravityEntity);

        Transform noGravityTransform = world.GetComponent<Transform>(noGravityEntity);
        Velocity noGravityVelocity = world.GetComponent<Velocity>(noGravityEntity);

        Assert.InRange(gravityTransform.Position.Y, 4.9f, 5.2f);
        Assert.InRange(gravityVelocity.Linear.Y, -9.82f, -9.80f);

        Assert.InRange(noGravityTransform.Position.Y, 9.99f, 10.01f);
        Assert.InRange(noGravityVelocity.Linear.Y, -0.01f, 0.01f);
    }
    
    [Theory]
    [InlineData(0f, 1f, 0f, 0f, -0.5f)]
    [InlineData(0f, 0f, 0f, 2f, 2.5f)]
    [InlineData(1f, 0f, 90f, 0f, -0.5f)]
    public void UpdateRespectsColliderOffsets(
        float offsetX,
        float offsetY,
        float rotationZ,
        float groundOffsetY,
        float expectedY)
    {
        World world = new();
        using var physicsSystem = new BepuPhysicsSystem();

        Entity entity = world.CreateEntity();

        world.AddComponent(entity, new Transform()
        {
            Position = new Vector3(0, 5, 0),
            Rotation = new Vector3(0, 0, rotationZ)
        });

        world.AddComponent(entity, new Velocity());

        world.AddComponent(entity, new RigidBody()
        {
            UseGravity = true
        });

        world.AddComponent(entity, new BoxCollider()
        {
            Size = new Vector3(1, 1, 1),
            Offset = new Vector3(offsetX, offsetY, 0)
        });

        Entity ground = world.CreateEntity();

        world.AddComponent(ground, new Transform()
        {
            Position = new Vector3(0, -0.5f, 0),
            Scale = new Vector3(100, 1, 100)
        });

        world.AddComponent(ground, new BoxCollider()
        {
            Size = new Vector3(100, 1, 100),
            Offset = new Vector3(0, groundOffsetY, 0)
        });

        physicsSystem.RegisterEntities(world);

        const double deltaTime = 1.0 / 60.0;
        
        for (int i = 0; i < 300; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }
        
        Transform transform = world.GetComponent<Transform>(entity);
        Velocity velocity = world.GetComponent<Velocity>(entity);

        Assert.InRange(
            transform.Position.Y,
            expectedY - 0.05f,
            expectedY + 0.05f);

        Assert.InRange(velocity.Linear.Y, -0.05f, 0.05f);
    }
    
    
    [Theory]
    [InlineData(false, 90.0f, MathF.PI / 2)]
    [InlineData(true, 0.0f, 0.0f)]
    public void UpdateRespectsRotationLock(
        bool lockRotation,
        float expectedRotation,
        float expectedAngularVelocity)
    {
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

        world.AddComponent(entity, new RigidBody()
        {
            Mass = 1.0f,
            UseGravity = false,
            LockRotation = lockRotation
        });

        world.AddComponent(entity, new BoxCollider());

        physicsSystem.RegisterEntities(world);

        const double deltaTime = 1.0 / 60.0;
        
        for (int i = 0; i < 60; i++)
        {
            physicsSystem.Update(world, deltaTime);
        }
        
        Transform transform = world.GetComponent<Transform>(entity);
        Velocity velocity = world.GetComponent<Velocity>(entity);

        Assert.InRange(
            transform.Rotation.Y,
            expectedRotation - 0.5f,
            expectedRotation + 0.5f);

        Assert.InRange(
            velocity.Angular.Y,
            expectedAngularVelocity - 0.01f,
            expectedAngularVelocity + 0.01f);
    }
}