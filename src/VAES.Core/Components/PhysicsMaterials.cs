namespace VAES.Core.Components;

public static class PhysicsMaterials
{
    public static PhysicsMaterial Ice => new PhysicsMaterial()
    {
        Friction = 0.05f
    };

    public static PhysicsMaterial Rubber => new PhysicsMaterial()
    {
        Friction = 0.8f,
        SpringFrequency = 10.0f,
        DampingRatio = 0.1f,
        MaximumRecoveryVelocity = 20.0f
    };

    public static PhysicsMaterial Default => new PhysicsMaterial();
}