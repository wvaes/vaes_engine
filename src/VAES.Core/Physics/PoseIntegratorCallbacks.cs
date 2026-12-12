using System.Numerics;
using BepuPhysics;
using BepuUtilities;

namespace VAES.Core.Physics;

public struct PoseIntegratorCallbacks : IPoseIntegratorCallbacks
{
    private readonly HashSet<BodyHandle> _gravityDisabledBodies;
    private Simulation _simulation = null!;
    private readonly Vector3 _gravity;
    private Vector3Wide _gravityWideDt;

    public PoseIntegratorCallbacks(Vector3 gravity, HashSet<BodyHandle> gravityDisabledBodies)
    {
        _gravity = gravity;
        _gravityDisabledBodies = gravityDisabledBodies;
    }
    
    public void Initialize(Simulation simulation)
    {
        _simulation = simulation;
    }

    public void PrepareForIntegration(float dt)
    {
        _gravityWideDt = Vector3Wide.Broadcast(_gravity * dt);
    }

    public void IntegrateVelocity(Vector<int> bodyIndices, Vector3Wide position, QuaternionWide orientation,
        BodyInertiaWide localInertia, Vector<int> integrationMask, int workerIndex, Vector<float> dt, ref BodyVelocityWide velocity)
    {
        Span<float> gravityTimeSteps = stackalloc float[Vector<float>.Count];

        for (int i = 0; i < Vector<float>.Count; i++)
        {
            gravityTimeSteps[i] = 0.0f;

            if (integrationMask[i] == 0)
            {
                continue;
            }

            BodyHandle bodyHandle =
                _simulation.Bodies.ActiveSet.IndexToHandle[bodyIndices[i]];

            if (!_gravityDisabledBodies.Contains(bodyHandle))
            {
                gravityTimeSteps[i] = dt[i];
            }
        }

        Vector<float> gravityDt = new Vector<float>(gravityTimeSteps);

        velocity.Linear.X += new Vector<float>(_gravity.X) * gravityDt;
        velocity.Linear.Y += new Vector<float>(_gravity.Y) * gravityDt;
        velocity.Linear.Z += new Vector<float>(_gravity.Z) * gravityDt;
    }

    public AngularIntegrationMode AngularIntegrationMode { get; }
    public bool AllowSubstepsForUnconstrainedBodies { get; }
    public bool IntegrateVelocityForKinematics { get; }
}