using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuUtilities.Memory;
using VAES.Core.Components;

namespace VAES.Core.Physics;

public class PhysicsSimulation : IDisposable
{
    private readonly HashSet<StaticHandle> _triggers = new();
    public IReadOnlySet<StaticHandle> Triggers => _triggers;
    private readonly Dictionary<CollidableReference, PhysicsMaterial> _materials = new();    
    private readonly HashSet<BodyHandle> _gravityDisabledBodies = new();
    private readonly BufferPool _bufferPool;
    public Simulation Simulation { get; }

    public PhysicsSimulation()
    {
        _bufferPool = new BufferPool();
        Simulation = Simulation.Create(_bufferPool, new NarrowPhaseCallbacks(_materials, _triggers), new PoseIntegratorCallbacks(new Vector3(0, -9.81f, 0), _gravityDisabledBodies), new SolveDescription(8, 1));
    }

    public void Update(double deltaTime)
    {
        Simulation.Timestep((float)deltaTime);
    }
    
    public void RegisterTrigger(StaticHandle handle)
    {
        _triggers.Add(handle);
    }
    
    public void SetUseGravity(BodyHandle bodyHandle, bool useGravity)
    {
        if (useGravity)
        {
            _gravityDisabledBodies.Remove(bodyHandle);
        }
        else
        {
            _gravityDisabledBodies.Add(bodyHandle);
        }
    }

    public void SetMaterial(CollidableReference collidable, PhysicsMaterial material)
    {
        _materials[collidable] = material;
    }

    public void Dispose()
    {
        Simulation.Dispose();
        _bufferPool.Clear();
    }
}