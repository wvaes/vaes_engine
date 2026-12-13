namespace VAES.Core.Components;

public class RigidBody
{
    public float Mass { get; set; } = 1.0f; // kg
    public bool UseGravity { get; set; } = true; // use gravity
    public bool IsStatic { get; set; } = false; // the object doesnt move
    public bool LockRotation { get; set; } = false;
}