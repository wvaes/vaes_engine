using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class CollisionSystem
{
    private const float GroundHeight = 0.0f;

    public void Update(World world)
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
                    if (!rigidBody.IsStatic)
                    {
                        float bottom = transform.Position.Y + collider.Offset.Y - collider.Size.Y / 2;
                        if (bottom < GroundHeight)
                        {
                            transform.Position = new Vector3(transform.Position.X, GroundHeight + collider.Size.Y / 2 - collider.Offset.Y, transform.Position.Z);
                            if (velocity.Linear.Y < 0)
                            {
                                velocity.Linear = new Vector3(velocity.Linear.X, 0, velocity.Linear.Z);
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

        bool staticA = IsStatic(world, entityA);
        bool staticB = IsStatic(world, entityB);

        if (!staticA && staticB)
        {
            transformA.Position += correction;
        }
        else if (staticA && !staticB)
        {
            transformB.Position -= correction;
        }
        else if (!staticA && !staticB)
        {
            transformA.Position += correction / 2;
            transformB.Position -= correction / 2;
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
        CorrectVelocity(world, entityA, correction);
        CorrectVelocity(world, entityB, -correction);
    }

    private void CorrectVelocity(World world, Entity entity, Vector3 correction)
    {
        if (IsStatic(world, entity) || !world.HasComponent<Velocity>(entity))
        {
            return;
        }

        Velocity velocity = world.GetComponent<Velocity>(entity);
        Vector3 linear = velocity.Linear;

        if (correction.X != 0 && linear.X * correction.X < 0)
        {
            linear.X = 0;
        }
        else if (correction.Y != 0 && linear.Y * correction.Y < 0)
        {
            linear.Y = 0;
        }
        else if (correction.Z != 0 && linear.Z * correction.Z < 0)
        {
            linear.Z = 0;
        }

        velocity.Linear = linear;
    }
}