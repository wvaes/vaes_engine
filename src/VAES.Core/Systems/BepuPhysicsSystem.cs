using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using VAES.Core.Components;
using VAES.Core.ECS;
using VAES.Core.Physics;

namespace VAES.Core.Systems;

public class BepuPhysicsSystem : IDisposable
{
    private readonly PhysicsSimulation _physicsSimulation = new();
    private readonly Dictionary<int, BodyHandle> _bodyHandles = new();
    private readonly Dictionary<int, StaticHandle> _staticHandles = new();
    public int RegisteredDynamicBodyCount => _bodyHandles.Count;
    public int RegisteredStaticColliderCount => _staticHandles.Count;

    public void RegisterEntities(World world)
    {
        RegisterDynamicBodies(world);
        RegisterStaticColliders(world);
    }

    public void Update(World world, double deltaTime)
    {
        _physicsSimulation.Update(deltaTime);
        SynchronizeBodies(world);
    }

    private Quaternion ToQuaternion(Vector3 rotation)
    {
        const float degreesToRadians = MathF.PI / 180.0f;
        float yaw = rotation.Y * degreesToRadians;
        float pitch = rotation.X * degreesToRadians;
        float roll = rotation.Z * degreesToRadians;
        
        return Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll);
    }
    
    private Vector3 ToEuler(Quaternion orientation)
    {
        Matrix4x4 matrix = Matrix4x4.CreateFromQuaternion(
            Quaternion.Normalize(orientation));

        float pitch = MathF.Asin( Math.Clamp(-matrix.M32, -1.0f, 1.0f));

        float yaw;
        float roll;

        if (MathF.Abs(matrix.M32) < 0.999999f)
        {
            yaw = MathF.Atan2(matrix.M31, matrix.M33);
            roll = MathF.Atan2(matrix.M12, matrix.M22);
        }
        else
        {
            yaw = MathF.Atan2(-matrix.M13, matrix.M11);
            roll = 0.0f;
        }

        const float radiansToDegrees = 180.0f / MathF.PI;

        return new Vector3(pitch, yaw, roll) * radiansToDegrees;
    }
    
    public void SetHorizontalVelocity(Entity entity, Vector3 velocity)
    {
        if (!_bodyHandles.TryGetValue(entity.Id, out BodyHandle bodyHandle))
        {
            return;
        }

        BodyReference body =
            _physicsSimulation.Simulation.Bodies[bodyHandle];

        body.Awake = true;

        body.Velocity.Linear = new Vector3(
            velocity.X,
            body.Velocity.Linear.Y,
            velocity.Z
        );
    }

    private void SynchronizeBodies(World world)
    {
        foreach (Entity entity in world.GetEntitiesWith<RigidBody>())
        {
            if (!_bodyHandles.TryGetValue(entity.Id, out BodyHandle bodyHandle))
            {
                continue;
            }

            if (!world.HasComponent<Transform>(entity)
                || !world.HasComponent<Velocity>(entity)
                || !world.HasComponent<BoxCollider>(entity))
            {
                continue;
            }

            BodyReference bodyReference = _physicsSimulation.Simulation.Bodies[bodyHandle];

            Transform transform = world.GetComponent<Transform>(entity);
            Velocity velocity = world.GetComponent<Velocity>(entity);
            BoxCollider collider = world.GetComponent<BoxCollider>(entity);

            Vector3 rotatedOffset = Vector3.Transform(collider.Offset, bodyReference.Pose.Orientation);

            transform.Position = bodyReference.Pose.Position - rotatedOffset;
            transform.Rotation = ToEuler(bodyReference.Pose.Orientation);

            velocity.Linear = bodyReference.Velocity.Linear;
            velocity.Angular = bodyReference.Velocity.Angular;
        }
    }

    public void RegisterDynamicBodies(World world)
    {
        foreach (Entity entity in world.GetEntitiesWith<RigidBody>())
        {
            if (!world.HasComponent<Transform>(entity)
                || !world.HasComponent<BoxCollider>(entity)
                || !world.HasComponent<Velocity>(entity))
            {
                continue;
            }

            Transform transform = world.GetComponent<Transform>(entity);
            Velocity velocity = world.GetComponent<Velocity>(entity);
            BoxCollider collider = world.GetComponent<BoxCollider>(entity);
            RigidBody rigidBody = world.GetComponent<RigidBody>(entity);
            if (rigidBody.IsStatic == true
                || collider.IsTrigger == true
                || _bodyHandles.ContainsKey(entity.Id))
            {
                continue;
            }

            Box box = new Box(
                collider.Size.X,
                collider.Size.Y,
                collider.Size.Z);
            TypedIndex typedIndex = _physicsSimulation.Simulation.Shapes.Add(box);
            BodyInertia bodyInertia = box.ComputeInertia(rigidBody.Mass);

            if (rigidBody.LockRotation)
            {
                bodyInertia.InverseInertiaTensor = default;
            }

            Quaternion orientation = ToQuaternion(transform.Rotation);

            Vector3 rotatedOffset = Vector3.Transform(
                collider.Offset,
                orientation);

            Vector3 colliderPosition = transform.Position + rotatedOffset;

            RigidPose pose = new RigidPose(colliderPosition, orientation);
            
            BodyDescription description = BodyDescription.CreateDynamic(pose, bodyInertia, typedIndex, 0.01f);
           
            description.Velocity.Linear = velocity.Linear;
            description.Velocity.Angular = rigidBody.LockRotation ? Vector3.Zero : velocity.Angular;

            BodyHandle bodyHandle = _physicsSimulation.Simulation.Bodies.Add(description);
            _bodyHandles.Add(entity.Id, bodyHandle);
            _physicsSimulation.SetUseGravity(bodyHandle, rigidBody.UseGravity);
            _physicsSimulation.SetMaterial(new CollidableReference(CollidableMobility.Dynamic, bodyHandle), collider.Material);
        }
    }
    public bool IsGrounded(World world, Entity entity)
    {
        
        if (!_bodyHandles.TryGetValue(entity.Id, out BodyHandle bodyHandle)
            || !world.HasComponent<BoxCollider>(entity))
        {
            return false;
        }

        BodyReference body = _physicsSimulation.Simulation.Bodies[bodyHandle];

        BoxCollider collider = world.GetComponent<BoxCollider>(entity);

        Vector3 origin = body.Pose.Position;
        Vector3 direction = -Vector3.UnitY;

        float rayLength = collider.Size.Y / 2.0f + 0.1f;

        GroundRayHitHandler hitHandler = new(bodyHandle, _physicsSimulation.Triggers);

        _physicsSimulation.Simulation.RayCast(
            origin,
            direction,
            rayLength,
            ref hitHandler);

        return hitHandler.HasHit;
    }
    
    public bool TryJump(World world, Entity entity, float jumpSpeed)
    {
        if (!_bodyHandles.TryGetValue(entity.Id, out BodyHandle bodyHandle))
        {
            return false;
        }

        BodyReference body = _physicsSimulation.Simulation.Bodies[bodyHandle];

        if (body.Velocity.Linear.Y > 0.1f || !IsGrounded(world, entity))
        {
            return false;
        }

        body.Awake = true;

        body.Velocity.Linear = new Vector3(
            body.Velocity.Linear.X,
            jumpSpeed,
            body.Velocity.Linear.Z);

        return true;
    }

    public void RegisterStaticColliders(World world)
    {
        foreach (Entity entity in world.GetEntitiesWith<BoxCollider>())
        {
            if (!world.HasComponent<Transform>(entity) || _staticHandles.ContainsKey(entity.Id))
            {
                continue;
            }

            Transform transform = world.GetComponent<Transform>(entity);
            BoxCollider collider = world.GetComponent<BoxCollider>(entity);

            if (world.HasComponent<RigidBody>(entity))
            {
                RigidBody rigidBody = world.GetComponent<RigidBody>(entity);
                if (!rigidBody.IsStatic)
                {
                    continue;
                }
            }

            Box box = new Box(
                collider.Size.X,
                collider.Size.Y,
                collider.Size.Z);
            TypedIndex shapeIndex = _physicsSimulation.Simulation.Shapes.Add(box);
            Quaternion orientation = ToQuaternion(transform.Rotation);

            Vector3 rotatedOffset = Vector3.Transform(
                collider.Offset,
                orientation);

            Vector3 colliderPosition = transform.Position + rotatedOffset;

            RigidPose pose = new RigidPose(colliderPosition, orientation);
            StaticDescription staticDescription = new StaticDescription(pose, shapeIndex);
            StaticHandle staticHandle = _physicsSimulation.Simulation.Statics.Add(staticDescription);
            _staticHandles.Add(entity.Id, staticHandle);
            _physicsSimulation.SetMaterial(new CollidableReference(staticHandle), collider.Material);
            
            if (collider.IsTrigger)
            {
                _physicsSimulation.RegisterTrigger(staticHandle);
            }
        }
    }
    
    public List<Entity> GetOverlappingEntities(
        World world, Entity trigger)
    {
        List<Entity> overlappingEntities = new();

        if (!_staticHandles.TryGetValue(
                trigger.Id, out StaticHandle staticHandle)
            || !_physicsSimulation.Triggers.Contains(staticHandle))
        {
            return overlappingEntities;
        }

        BoxCollider triggerCollider =
            world.GetComponent<BoxCollider>(trigger);

        Box triggerBox = new(
            triggerCollider.Size.X,
            triggerCollider.Size.Y,
            triggerCollider.Size.Z);

        RigidPose triggerPose =
            _physicsSimulation.Simulation.Statics[staticHandle].Pose;

        foreach (Entity entity in world.GetEntitiesWith<BoxCollider>())
        {
            if (!_bodyHandles.TryGetValue(
                    entity.Id, out BodyHandle bodyHandle))
            {
                continue;
            }

            BoxCollider collider =
                world.GetComponent<BoxCollider>(entity);

            Box box = new(
                collider.Size.X,
                collider.Size.Y,
                collider.Size.Z);

            RigidPose pose =
                _physicsSimulation.Simulation.Bodies[bodyHandle].Pose;

            if (BoxOverlap.Intersects(
                    triggerBox, triggerPose, box, pose))
            {
                overlappingEntities.Add(entity);
            }
        }

        return overlappingEntities;
    }

    public void Dispose()
    {
        _physicsSimulation.Dispose();
    }
}