using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.Trees;

namespace VAES.Core.Physics;

public struct GroundRayHitHandler : IRayHitHandler
{
    private readonly IReadOnlySet<StaticHandle> _triggers;
    private readonly BodyHandle _ignoreBody;
    public bool HasHit { get; private set; }

    public GroundRayHitHandler(BodyHandle ignoreBody, IReadOnlySet<StaticHandle> triggers)
    {
        _ignoreBody = ignoreBody;
        _triggers = triggers;
        HasHit = false;
    }
    public bool AllowTest(CollidableReference collidable)
    {
        if (collidable.Mobility == CollidableMobility.Static)
        {
            return !_triggers.Contains(collidable.StaticHandle);
        }

        return !collidable.BodyHandle.Equals(_ignoreBody);
    }

    public bool AllowTest(CollidableReference collidable, int childIndex)
    {
        return AllowTest(collidable);
    }

    public void OnRayHit(in RayData ray, ref float maximumT, float t, in Vector3 normal, CollidableReference collidable,
        int childIndex)
    {
        if (normal.Y >= 0.7)
        {
            HasHit = true;
            maximumT = t;
        }
    }
}