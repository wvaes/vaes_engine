using System.Numerics;
using BepuPhysics;
using BepuUtilities.Memory;

namespace VAES.Core.Physics;

public class PhysicsSimulation : IDisposable
{
    private readonly HashSet<BodyHandle> _gravityDisabledBodies = new();
    private readonly BufferPool _bufferPool;
    public Simulation Simulation { get; }

    public PhysicsSimulation()
    {
        _bufferPool = new BufferPool();
        Simulation = Simulation.Create(_bufferPool, new NarrowPhaseCallbacks(), new PoseIntegratorCallbacks(new Vector3(0, -9.81f, 0), _gravityDisabledBodies), new SolveDescription(8, 1));
    }

    public void Update(double deltaTime)
    {
        Simulation.Timestep((float)deltaTime);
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

    public void Dispose()
    {
        Simulation.Dispose();
        _bufferPool.Clear();
    }
}