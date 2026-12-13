using System.Numerics;
using VAES.Core.Components;

namespace VAES.Core.ECS;

public static class WorldValidator
{
    public static Entity ValidateWorld(World world)
    {
        Entity player = world.GetEntitiesWith<Player>().Single();
        if (!world.HasComponent<CharacterController>(player))
        {
            throw new InvalidDataException("The player requires a CharacterController.");
        }
        
        foreach (Entity entity in world.GetAllEntities())
        {
            bool hasCollider = world.HasComponent<BoxCollider>(entity);
            bool hasBody = world.HasComponent<RigidBody>(entity);
            bool hasTransform = world.HasComponent<Transform>(entity);
            bool hasVelocity = world.HasComponent<Velocity>(entity);
            if (hasTransform)
            {
                Transform transform = world.GetComponent<Transform>(entity);
                if (!IsFinite(transform.Position) || !IsFinite(transform.Rotation) || !IsFinite(transform.Scale))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid transform.");
                }
            }
            if (hasCollider)
            {
                BoxCollider collider = world.GetComponent<BoxCollider>(entity);
                if (!hasTransform || !IsFinite(collider.Size) || !IsFinite(collider.Offset)
                    || collider.Size.X <= 0 || collider.Size.Y <= 0 || collider.Size.Z <= 0)
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid collider or missing transform.");
                }

                if (!float.IsFinite(collider.Material.Friction) || collider.Material.Friction < 0.0f)
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid friction");
                }
            }
            if (hasBody)
            {
                RigidBody body = world.GetComponent<RigidBody>(entity);
                if (!hasCollider || !hasTransform ||
                    (!body.IsStatic && (!hasVelocity || !float.IsFinite(body.Mass) || body.Mass <= 0)))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid rigid body or missing components.");
                }
            }
            if (hasVelocity)
            {
                Velocity velocity = world.GetComponent<Velocity>(entity);
                if (!IsFinite(velocity.Linear) || !IsFinite(velocity.Angular))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid velocity.");
                }
            }
            if (world.HasComponent<CharacterController>(entity))
            {
                if (!hasBody || !hasCollider || !hasTransform || !hasVelocity
                    || world.GetComponent<RigidBody>(entity).IsStatic ||
                    world.GetComponent<BoxCollider>(entity).IsTrigger)
                {
                    throw new InvalidDataException($"Entity {entity.Id}: a character requires a dynamic, solid body.");
                }
                
                CharacterController controller = world.GetComponent<CharacterController>(entity);
                if (!float.IsFinite(controller.MoveSpeed) || controller.MoveSpeed < 0
                                                          || !float.IsFinite(controller.JumpSpeed) ||
                                                          controller.JumpSpeed < 0 ||
                                                          !IsFinite(controller.MoveDirection))
                {
                    throw new InvalidDataException($"Entity {entity.Id}: invalid character movement settings.");
                }
            }

            if (world.HasComponent<Water>(entity))
            {
                if (!hasTransform || !hasCollider
                                  || !world.GetComponent<BoxCollider>(entity).IsTrigger
                                  || (hasBody && !world.GetComponent<RigidBody>(entity).IsStatic))
                {
                    throw new InvalidDataException(
                        $"Entity {entity.Id}: water requires a static trigger collider.");
                }
            }
        }
        return player;
    }
    
    private static bool IsFinite(Vector3 value)
    {
        return float.IsFinite(value.X) 
               && float.IsFinite(value.Y) 
               && float.IsFinite(value.Z);
    }
}