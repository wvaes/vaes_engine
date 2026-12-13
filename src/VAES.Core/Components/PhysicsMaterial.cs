namespace VAES.Core.Components;

public class PhysicsMaterial
{
    public float Friction { get; set; } = 0.5f;
    public float SpringFrequency { get; set; } = 30.0f;
    public float DampingRatio { get; set; } = 1.0f;
    public float MaximumRecoveryVelocity { get; set; } = 2.0f;

}