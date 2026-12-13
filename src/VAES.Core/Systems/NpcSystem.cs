using VAES.Core.Components;
using VAES.Core.ECS;
using System.Numerics;

namespace VAES.Core.Systems;

public class NpcSystem
{
    private const float IdleDuration = 3.0f;
    private const float WanderDuration = 5.0f;
    private const float FleeSpeedMultiplier = 1.5f;
    private const float SeekWaterSpeedMultiplier = 1.5f;

    public void Update(World world, double deltaTime)
    {
        foreach (Entity entity in world.GetEntitiesWith<Npc>())
        {
            if (!world.HasComponent<Transform>(entity) || !world.HasComponent<Velocity>(entity))
            {
                continue;
            }

            Transform transform = world.GetComponent<Transform>(entity);
            Velocity velocity = world.GetComponent<Velocity>(entity);
            Npc npc = world.GetComponent<Npc>(entity);
            npc.StateTimer += (float)deltaTime;
            Entity? danger = FindDanger(world, entity);
            bool isBurning = false;

            if (world.HasComponent<Combustible>(entity))
            {
                Combustible combustible = world.GetComponent<Combustible>(entity);
                isBurning = combustible.IsBurning;
            }

            if (isBurning)
            {
                if (npc.State != NpcState.SeekingWater)
                {
                    npc.State = NpcState.SeekingWater;
                    npc.StateTimer = 0.0f;
                }
            }
            else if (danger != null && npc.State != NpcState.Fleeing)
            {
                npc.State = NpcState.Fleeing;
                npc.StateTimer = 0.0f;
            }

            switch (npc.State)
            {
                case NpcState.Idle:
                    if (npc.StateTimer >= IdleDuration)
                    {
                        npc.State = NpcState.Wandering;
                        Vector3 wanderDirection = GetRandomDirection();
                        if (npc.ObstacleAvoidanceEnabled && world.HasComponent<BoxCollider>(entity))
                        {
                            wanderDirection = GetAvailableDirection(world, entity, wanderDirection);
                        }

                        SetDesiredVelocity(world, entity, wanderDirection * npc.MovementSpeed);
                        npc.StateTimer = 0.0f;
                    }

                    break;

                case NpcState.Wandering:
                    if (npc.StateTimer >= WanderDuration)
                    {
                        npc.State = NpcState.Idle;
                        SetDesiredVelocity(world, entity, Vector3.Zero);
                        npc.StateTimer = 0.0f;
                    }
                    else
                    {
                        if (npc.ObstacleAvoidanceEnabled && world.HasComponent<BoxCollider>(entity))
                        {
                            Vector3 movementDirection =
                                world.HasComponent<CharacterController>(entity)
                                    ? world.GetComponent<CharacterController>(entity).MoveDirection
                                    : velocity.Linear;

                            movementDirection.Y = 0.0f;

                            if (movementDirection != Vector3.Zero)
                            {
                                Vector3 wanderDirection = Vector3.Normalize(movementDirection);

                                wanderDirection = GetAvailableDirection(
                                    world, entity, wanderDirection);

                                SetDesiredVelocity(
                                    world, entity, wanderDirection * npc.MovementSpeed);
                            }
                        }
                    }

                    break;
                case NpcState.Fleeing:
                    if (danger != null)
                    {
                        Transform transformDanger = world.GetComponent<Transform>(danger);
                        Vector3 fleeDirection = GetFleeDirection(transform.Position, transformDanger.Position);
                        if (npc.ObstacleAvoidanceEnabled && world.HasComponent<BoxCollider>(entity))
                        {
                            fleeDirection = GetAvailableDirection(world, entity, fleeDirection);
                        }

                        SetDesiredVelocity(world, entity, fleeDirection * npc.MovementSpeed * FleeSpeedMultiplier);
                    }

                    if (danger == null)
                    {
                        npc.State = NpcState.Idle;
                        npc.StateTimer = 0.0f;
                        SetDesiredVelocity(world, entity, Vector3.Zero);
                    }

                    break;
                case NpcState.SeekingWater:
                    if (!isBurning)
                    {
                        npc.State = NpcState.Idle;
                        npc.StateTimer = 0.0f;
                        SetDesiredVelocity(world, entity, Vector3.Zero);
                        break;
                    }

                    Entity? nearestWater = FindNearestWater(world, entity);
                    if (nearestWater is Entity waterEntity)
                    {
                        Transform waterTransform = world.GetComponent<Transform>(waterEntity);
                        Vector3 direction = waterTransform.Position - transform.Position;
                        direction.Y = 0.0f;

                        if (direction != Vector3.Zero)
                        {
                            direction = Vector3.Normalize(direction);
                        }

                        if (npc.ObstacleAvoidanceEnabled && world.HasComponent<BoxCollider>(entity))
                        {
                            direction = GetAvailableDirection(world, entity, direction);
                        }

                        SetDesiredVelocity(world, entity, direction * npc.MovementSpeed * SeekWaterSpeedMultiplier);
                    }
                    else
                    {
                        SetDesiredVelocity(world, entity, Vector3.Zero);
                    }

                    break;
            }
        }
    }

    private Vector3 GetRandomDirection()
    {
        float x = Random.Shared.NextSingle() * 2.0f - 1.0f;
        float z = Random.Shared.NextSingle() * 2.0f - 1.0f;
        Vector3 randomDirection = new Vector3(x, 0, z);
        if (randomDirection == Vector3.Zero)
        {
            return Vector3.UnitX;
        }

        return Vector3.Normalize(randomDirection);
    }

    private List<Entity> GetNearbyEntities(World world, Entity npcEntity)
    {
        List<Entity> entities = new List<Entity>();
        Transform transformNpc = world.GetComponent<Transform>(npcEntity);
        Npc npc = world.GetComponent<Npc>(npcEntity);
        foreach (Entity entity in world.GetEntitiesWith<Transform>())
        {
            if (entity.Id == npcEntity.Id)
            {
                continue;
            }

            Transform transform = world.GetComponent<Transform>(entity);
            float distance = Vector3.Distance(transformNpc.Position, transform.Position);
            if (distance <= npc.DetectionRadius)
            {
                entities.Add(entity);
            }
        }

        return entities;
    }

    private Entity? FindDanger(World world, Entity npcEntity)
    {
        Npc npc = world.GetComponent<Npc>(npcEntity);
        foreach (Entity entity in GetNearbyEntities(world, npcEntity))
        {
            if (world.HasComponent<Temperature>(entity))
            {
                Temperature temperature = world.GetComponent<Temperature>(entity);
                if (temperature.Celsius >= npc.DangerTemperature)
                {
                    return entity;
                }
            }
        }

        return null;
    }

    private Vector3 GetFleeDirection(Vector3 npcPosition, Vector3 dangerPosition)
    {
        Vector3 direction = npcPosition - dangerPosition;
        direction.Y = 0.0f;
        if (direction == Vector3.Zero)
        {
            return GetRandomDirection();
        }

        return Vector3.Normalize(direction);
    }

    private Entity? FindNearestWater(World world, Entity npcEntity)
    {
        Entity? nearestWater = null;
        float nearestDistance = float.MaxValue;
        Transform npcTransform = world.GetComponent<Transform>(npcEntity);
        foreach (Entity waterEntity in world.GetEntitiesWith<Water>())
        {
            if (world.HasComponent<Transform>(waterEntity))
            {
                Transform waterTransform = world.GetComponent<Transform>(waterEntity);
                float distance = Vector3.Distance(npcTransform.Position, waterTransform.Position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestWater = waterEntity;
                }
            }
        }

        return nearestWater;
    }

    private bool IsDirectionBlocked(World world, Entity npcEntity, Vector3 direction)
    {
        Transform npcTransform = world.GetComponent<Transform>(npcEntity);
        Npc npc = world.GetComponent<Npc>(npcEntity);
        BoxCollider npcCollider = world.GetComponent<BoxCollider>(npcEntity);
        Vector3 predictedPosition = npcTransform.Position + direction * npc.ObstacleDetectionDistance;
        Vector3 predictedCenter = predictedPosition + npcCollider.Offset;
        foreach (Entity entity in world.GetEntitiesWith<BoxCollider>())
        {
            if (entity.Id == npcEntity.Id)
            {
                continue;
            }

            if (!world.HasComponent<Transform>(entity))
            {
                continue;
            }

            BoxCollider collider = world.GetComponent<BoxCollider>(entity);
            Transform transform = world.GetComponent<Transform>(entity);

            if (collider.IsTrigger)
            {
                continue;
            }

            Vector3 obstacleCenter = transform.Position + collider.Offset;
            Vector3 distance = Vector3.Abs(predictedCenter - obstacleCenter);
            Vector3 halfSize = (npcCollider.Size + collider.Size) / 2.0f;

            if (distance.X < halfSize.X
                && distance.Y < halfSize.Y
                && distance.Z < halfSize.Z)
            {
                return true;
            }
        }

        return false;
    }

    private Vector3 GetAvailableDirection(World world, Entity npcEntity, Vector3 desiredDirection)
    {
        if (!IsDirectionBlocked(world, npcEntity, desiredDirection))
        {
            return desiredDirection;
        }

        Vector3 left = new Vector3(desiredDirection.Z, 0, -desiredDirection.X);
        Vector3 right = new Vector3(-desiredDirection.Z, 0, desiredDirection.X);

        if (!IsDirectionBlocked(world, npcEntity, left))
        {
            return left;
        }

        if (!IsDirectionBlocked(world, npcEntity, right))
        {
            return right;
        }

        return Vector3.Zero;
    }

    private void SetDesiredVelocity(World world, Entity entity, Vector3 desiredVelocity)
    {
        if (world.HasComponent<CharacterController>(entity))
        {
            CharacterController controller = world.GetComponent<CharacterController>(entity);
            desiredVelocity.Y = 0.0f;
            controller.MoveSpeed = desiredVelocity.Length();
            controller.MoveDirection =
                desiredVelocity == Vector3.Zero ? Vector3.Zero : Vector3.Normalize(desiredVelocity);
        }
        else
        {
            Velocity velocity = world.GetComponent<Velocity>(entity);
            velocity.Linear = desiredVelocity;
        }
    }
}