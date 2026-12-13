using System.Numerics;
using VAES.Core.Components;
using VAES.Core.ECS;

namespace VAES.Core.Systems;

public class CharacterControllerSystem
{
    public void UpdateMovement(World world, BepuPhysicsSystem physicsSystem)
    {
        foreach (Entity entity in world.GetEntitiesWith<CharacterController>())
        {
            CharacterController characterController = world.GetComponent<CharacterController>(entity);
            Vector3 desiredVelocity = characterController.MoveDirection * characterController.MoveSpeed;
            physicsSystem.SetHorizontalVelocity(entity, desiredVelocity);

            if (characterController.JumpRequested)
            {
                physicsSystem.TryJump(world, entity, characterController.JumpSpeed);
                characterController.JumpRequested = false;
            }
        }
    }

    public void UpdateGroundedState(World world, BepuPhysicsSystem physicsSystem)
    {
        foreach (Entity entity in world.GetEntitiesWith<CharacterController>())
        {
            CharacterController characterController = world.GetComponent<CharacterController>(entity);
            characterController.IsGrounded = physicsSystem.IsGrounded(world, entity);
        }
    }
}