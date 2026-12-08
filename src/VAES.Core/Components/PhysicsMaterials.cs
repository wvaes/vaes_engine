namespace VAES.Core.Components;

public static class PhysicsMaterials
{
    public static PhysicsMaterial Ice => new PhysicsMaterial()
    {
        Friction = 0.05f,
        Restitution = 0.0f
    };

    public static PhysicsMaterial Rubber => new PhysicsMaterial()
    {
        Friction = 0.2f,
        Restitution = 1.0f
    };

    public static PhysicsMaterial Default => new PhysicsMaterial()
    {
        Friction = 0.0f,
        Restitution = 0.0f
    };
}