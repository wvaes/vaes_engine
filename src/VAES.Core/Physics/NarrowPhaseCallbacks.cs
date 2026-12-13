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

    public NarrowPhaseCallbacks(Dictionary<CollidableReference, PhysicsMaterial> materials)
    {
        _materials = materials;
    }
    public void Initialize(Simulation simulation)
    {
    }

    public bool AllowContactGeneration(int workerIndex, CollidableReference a, CollidableReference b, ref float speculativeMargin)
    {
        return a.Mobility == CollidableMobility.Dynamic || b.Mobility == CollidableMobility.Dynamic;
    }

    public bool ConfigureContactManifold<TManifold>(int workerIndex, CollidablePair pair, ref TManifold manifold,
        [UnscopedRef] out PairMaterialProperties pairMaterial) where TManifold : unmanaged, IContactManifold<TManifold>
    {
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
    
    public PhysicsMaterial GetMaterial(CollidableReference collidableReference)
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