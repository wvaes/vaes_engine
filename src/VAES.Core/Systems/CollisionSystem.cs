using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class CollisionSystem
{
    private const float GroundHeight = 0.0f;
    private const float BounceThreshold = 0.5f; 

    public void Update(World world, double deltaTime)
    {
        foreach (Entity entity in world.GetEntitiesWith<RigidBody>())
        {
            if (world.HasComponent<Transform>(entity) && world.HasComponent<Velocity>(entity))
            {
                if (world.HasComponent<BoxCollider>(entity))
                {
                    Transform transform = world.GetComponent<Transform>(entity);
                    Velocity velocity = world.GetComponent<Velocity>(entity);
                    RigidBody rigidBody = world.GetComponent<RigidBody>(entity);
                    BoxCollider collider = world.GetComponent<BoxCollider>(entity);
                    if (!rigidBody.IsStatic && !collider.IsTrigger)
                    {
                        float bottom = transform.Position.Y + collider.Offset.Y - collider.Size.Y / 2;
                        if (bottom < GroundHeight)
                        {
                            transform.Position = new Vector3(transform.Position.X, GroundHeight + collider.Size.Y / 2 - collider.Offset.Y, transform.Position.Z);
                            if (velocity.Linear.Y < 0)
                            {
                                Vector3 linear = velocity.Linear;
                                linear.Y = CalculateBounceVelocity(linear.Y, collider.Material.Restitution);
                                velocity.Linear = linear;
                            }

                            if (rigidBody.UseGravity && velocity.Linear.Y <= 0)
                            {
                                ApplyGroundFriction(velocity, collider.Material.Friction, deltaTime);
                            }
                        }
                    }
                }
            }
        }
        CheckEntityCollisions(world);
    }

    private bool IsStatic(World world, Entity entity)
    {
        if (!world.HasComponent<RigidBody>(entity))
        {
            return true;
        }

        return world.GetComponent<RigidBody>(entity).IsStatic;
    }

    private bool IsOverlapping(Vector3 minA, Vector3 maxA, Vector3 minB, Vector3 maxB)
    {
        return maxA.X > minB.X && minA.X < maxB.X
                               && maxA.Y > minB.Y && minA.Y < maxB.Y
                               && maxA.Z > minB.Z && minA.Z < maxB.Z;
    }

    private void CheckEntityCollisions(World world)
    {
        List<Entity> entities = world.GetEntitiesWith<BoxCollider>().ToList();
        for (int i = 0; i < entities.Count; i++)
        {
            for (int j = i + 1; j < entities.Count; j++)
            {
                Entity entityA = entities[i];
                Entity entityB = entities[j];

                BoxCollider colliderA = world.GetComponent<BoxCollider>(entityA);
                BoxCollider colliderB = world.GetComponent<BoxCollider>(entityB);

                if (colliderA.IsTrigger || colliderB.IsTrigger)
                {
                    continue;
                }

                if (world.HasComponent<Transform>(entityA) && world.HasComponent<Transform>(entityB))
                {
                    if (CheckCollision(world, entityA, entityB))
                    {
                        Console.WriteLine($"Collision: {entityA.Id} - {entityB.Id}");
                        ResolveCollision(world, entityA, entityB);
                    }
                }
            }
        }
    }

    private bool CheckCollision(World world, Entity entityA, Entity entityB)
    {
        Transform transformA = world.GetComponent<Transform>(entityA);
        BoxCollider colliderA = world.GetComponent<BoxCollider>(entityA);

        Transform transformB = world.GetComponent<Transform>(entityB);
        BoxCollider colliderB = world.GetComponent<BoxCollider>(entityB);

        Vector3 minA = GetMin(transformA, colliderA);
        Vector3 minB = GetMin(transformB, colliderB);
        Vector3 maxA = GetMax(transformA, colliderA);
        Vector3 maxB = GetMax(transformB, colliderB);

        return IsOverlapping(minA, maxA, minB, maxB);
    }

    private Vector3 GetMin(Transform transform, BoxCollider collider)
    {
        Vector3 center = transform.Position + collider.Offset;
        Vector3 halfSize = collider.Size / 2;
        Vector3 min = center - halfSize;
        return min;
    }

    private Vector3 GetMax(Transform transform, BoxCollider collider)
    {
        Vector3 center = transform.Position + collider.Offset;
        Vector3 halfSize = collider.Size / 2;
        Vector3 max = center + halfSize;
        return max;
    }

    private Vector3 GetOverlap(Vector3 minA, Vector3 maxA, Vector3 minB, Vector3 maxB)
    {
        float overlapX = Math.Min(maxA.X - minB.X, maxB.X - minA.X);
        float overlapY = Math.Min(maxA.Y - minB.Y, maxB.Y - minA.Y);
        float overlapZ = Math.Min(maxA.Z - minB.Z, maxB.Z - minA.Z);
        return new Vector3(overlapX, overlapY, overlapZ);
    }

    private Vector3 GetCorrection(Vector3 overlap, Vector3 centerA, Vector3 centerB)
    {
        if (overlap.X <= overlap.Y && overlap.X <= overlap.Z)
        {
            if (centerA.X < centerB.X)
            {
                return new Vector3(-overlap.X, 0, 0);
            }

            return new Vector3(overlap.X, 0, 0);
        }

        if (overlap.Y <= overlap.Z)
        {
            if (centerA.Y < centerB.Y)
            {
                return new Vector3(0, -overlap.Y, 0);
            }

            return new Vector3(0, overlap.Y, 0);
        }

        if (centerA.Z < centerB.Z)
        {
            return new Vector3(0, 0, -overlap.Z);
        }

        return new Vector3(0, 0, overlap.Z);
    }

    private void ApplyCorrection(World world, Entity entityA, Entity entityB, Vector3 correction)
    {
        Transform transformA = world.GetComponent<Transform>(entityA);
        Transform transformB = world.GetComponent<Transform>(entityB);

        float inverseMassaA = GetInverseMass(world, entityA);
        float inverseMassaB = GetInverseMass(world, entityB);
        float totalInverseMass = inverseMassaA + inverseMassaB;

        if (totalInverseMass == 0)
        {
            return;
        }
        
        float weightA = inverseMassaA / totalInverseMass;
        float weightB = inverseMassaB / totalInverseMass;

        transformA.Position += correction * weightA;
        transformB.Position -= correction * weightB;
    }

    private void ResolveImpulse(World world, Entity entityA, Entity entityB, Vector3 correction)
    {
        if (correction == Vector3.Zero)
        {
            return;
        }
        
        Vector3 normal = Vector3.Normalize(correction);
        float inverseMassaA = GetInverseMass(world, entityA);
        float inverseMassaB = GetInverseMass(world, entityB);
        float totalInverseMass = inverseMassaA + inverseMassaB;
        
        if (totalInverseMass == 0)
        {
            return;
        }

        Vector3 velocityA = Vector3.Zero;
        Vector3 velocityB = Vector3.Zero;

        if (world.HasComponent<Velocity>(entityA))
        {
            velocityA = world.GetComponent<Velocity>(entityA).Linear;
        }

        if (world.HasComponent<Velocity>(entityB))
        {
            velocityB = world.GetComponent<Velocity>(entityB).Linear;
        }

        Vector3 relativeVelocity = velocityA - velocityB;
        float velocityAlongNormal = Vector3.Dot(relativeVelocity, normal);
        if (velocityAlongNormal >= 0)
        {
            return;
        }

        BoxCollider colliderA = world.GetComponent<BoxCollider>(entityA);
        BoxCollider colliderB = world.GetComponent<BoxCollider>(entityB);
        float restitution = MathF.Min(colliderA.Material.Restitution, colliderB.Material.Restitution);
        if (MathF.Abs(velocityAlongNormal) < BounceThreshold)
        {
            restitution = 0;
        }

        float impulseMagnitude = -(1 + restitution) * velocityAlongNormal / totalInverseMass;
        Vector3 impulse = normal * impulseMagnitude;

        ApplyImpulse(world, entityA, impulse, inverseMassaA);
        ApplyImpulse(world, entityB, -impulse, inverseMassaB);

        Vector3 tangent = relativeVelocity - (velocityAlongNormal * normal);
        if (tangent.LengthSquared() < 0.000001f)
        {
            return;
        }

        tangent = Vector3.Normalize(tangent);
        float velocityAlongTangent = Vector3.Dot(relativeVelocity, tangent);
        float frictionImpulseMagnitude = -velocityAlongTangent / totalInverseMass;
        float friction = MathF.Sqrt(colliderA.Material.Friction * colliderB.Material.Friction);
        float maxFriction = impulseMagnitude * friction;
        frictionImpulseMagnitude = Math.Clamp(frictionImpulseMagnitude, -maxFriction, maxFriction);
        Vector3 frictionImpulse = tangent * frictionImpulseMagnitude;

        ApplyImpulse(world, entityA, frictionImpulse, inverseMassaA);
        ApplyImpulse(world, entityB, -frictionImpulse, inverseMassaB);
    }

    private void ApplyImpulse(World world, Entity entity, Vector3 impulse, float inverseMass)
    {
        if (inverseMass > 0 && world.HasComponent<Velocity>(entity))
        {
            Velocity velocityComponent = world.GetComponent<Velocity>(entity);
            velocityComponent.Linear += impulse * inverseMass;
        }
    }
    private void ResolveCollision(World world, Entity entityA, Entity entityB)
    {
        Transform transformA = world.GetComponent<Transform>(entityA);
        BoxCollider colliderA = world.GetComponent<BoxCollider>(entityA);
        
        Transform transformB = world.GetComponent<Transform>(entityB);
        BoxCollider colliderB = world.GetComponent<BoxCollider>(entityB);

        Vector3 minA = GetMin(transformA, colliderA);
        Vector3 minB = GetMin(transformB, colliderB);

        Vector3 maxA = GetMax(transformA, colliderA);
        Vector3 maxB = GetMax(transformB, colliderB);

        Vector3 overlap = GetOverlap(minA, maxA, minB, maxB);

        Vector3 centerA = transformA.Position + colliderA.Offset;
        Vector3 centerB = transformB.Position + colliderB.Offset;

        Vector3 correction = GetCorrection(overlap, centerA, centerB);
        ApplyCorrection(world, entityA, entityB, correction);
        ResolveImpulse(world, entityA, entityB, correction);
    }

    private float CalculateBounceVelocity(float velocity, float restitution)
    {
        if (MathF.Abs(velocity) < BounceThreshold)
        {
            return 0;
        }
        
        return -velocity * restitution;
    }

    private void ApplyGroundFriction(Velocity velocity, float friction, double deltaTime)
    {
        Vector3 horizontalVelocity = new Vector3(velocity.Linear.X, 0, velocity.Linear.Z);
        float speed = horizontalVelocity.Length();
        if (speed == 0)
        {
            return;
        }

        float reduction = friction * 9.81f * (float)deltaTime;
        float newSpeed = MathF.Max(0.0f, speed - reduction);
        
        Vector3 direction = Vector3.Normalize(horizontalVelocity);
        Vector3 newHorizontalVelocity = direction * newSpeed;
        
        velocity.Linear = new Vector3(newHorizontalVelocity.X, velocity.Linear.Y, newHorizontalVelocity.Z);
    }

    private float GetInverseMass(World world, Entity entity)
    {
        if (IsStatic(world, entity))
        {
            return 0;
        }

        RigidBody rigidBody = world.GetComponent<RigidBody>(entity);
        if (rigidBody.Mass <= 0)
        {
            throw new InvalidOperationException("Rigidbody mass must be greater or equal to 0.");
        }
        return 1.0f / rigidBody.Mass;
    }
}