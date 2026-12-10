using System.Numerics;

namespace VAES.Core.Components;

public class BoxCollider
{
    public Vector3 Size { get; set; } = Vector3.One;
    public Vector3 Offset { get; set; } = Vector3.Zero;
    public PhysicsMaterial Material { get; set; } = PhysicsMaterials.Default;
    public bool IsTrigger { get; set; } = false;
}