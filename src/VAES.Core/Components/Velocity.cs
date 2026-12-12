using System.Numerics;

namespace VAES.Core.Components;

public class Velocity
{
    public Vector3 Linear { get; set; } = Vector3.Zero;
    public Vector3 Angular { get; set; } = Vector3.Zero;
}