using System.Numerics;

namespace VAES.Core.Components;

public class CharacterController
{
    public float MoveSpeed { get; set; } = 5.0f;
    public float JumpSpeed { get; set; } = 5.0f;
    public Vector3 MoveDirection { get; set; } = Vector3.Zero;
    public bool JumpRequested { get; set; }
    public bool IsGrounded { get; set; }
}