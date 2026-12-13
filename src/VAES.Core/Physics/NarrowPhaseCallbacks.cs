using System.Diagnostics.CodeAnalysis;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;
using VAES.Core.Components;

namespace VAES.Core.Physics;

public struct NarrowPhaseCallbacks : INarrowPhaseCallbacks
{
    private readonly Dictionary<CollidableReference, PhysicsMaterial> _materials;
    private readonly HashSet<StaticHandle> _triggers;

    public NarrowPhaseCallbacks(Dictionary<CollidableReference, PhysicsMaterial> materials, HashSet<StaticHandle> triggers)
    {
        _materials = materials;
        _triggers = triggers;
    }
    public void Initialize(Simulation simulation)
    {
    }
    
    private bool IsTrigger(CollidableReference collidable)
    {
        return collidable.Mobility == CollidableMobility.Static
               && _triggers.Contains(collidable.StaticHandle);
    }

    public bool AllowContactGeneration(int workerIndex, CollidableReference a, CollidableReference b, ref float speculativeMargin)
    {
        return a.Mobility == CollidableMobility.Dynamic || b.Mobility == CollidableMobility.Dynamic;
    }

    public bool ConfigureContactManifold<TManifold>(int workerIndex, CollidablePair pair, ref TManifold manifold,
        [UnscopedRef] out PairMaterialProperties pairMaterial) where TManifold : unmanaged, IContactManifold<TManifold>
    {
        if (IsTrigger(pair.A) || IsTrigger(pair.B))
        {
            pairMaterial = default;
            return false;
        }
        PhysicsMaterial materialA = GetMaterial(pair.A);
        PhysicsMaterial materialB = GetMaterial(pair.B);

        pairMaterial.FrictionCoefficient =
            MathF.Sqrt(materialA.Friction * materialB.Friction);

        pairMaterial.MaximumRecoveryVelocity =
            MathF.Max(materialA.MaximumRecoveryVelocity,
                materialB.MaximumRecoveryVelocity);

        pairMaterial.SpringSettings = new SpringSettings(
            MathF.Min(materialA.SpringFrequency, materialB.SpringFrequency),
            MathF.Min(materialA.DampingRatio, materialB.DampingRatio));

        return true;
    }
    
    private PhysicsMaterial GetMaterial(CollidableReference collidableReference)
    {
        return _materials.TryGetValue(collidableReference, out PhysicsMaterial? material) ? material : PhysicsMaterials.Default;
    }

    public bool AllowContactGeneration(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB)
    {
        return true;
    }

    public bool ConfigureContactManifold(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB,
        ref ConvexContactManifold manifold)
    {
        return true;
    }

    public void Dispose()
    {
    }
}