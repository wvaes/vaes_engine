using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using VAES.Core.Physics;

namespace VAES.Core.Tests.Physics;

public class PhysicsSimulationTests
{
    [Fact]
    public void DynamicBoxFallsAndRestsOnGround()
    {
        using var physics = new PhysicsSimulation();
        Simulation simulation = physics.Simulation;

        Box box = new Box(1,1,1);
        TypedIndex boxShapeIndex = simulation.Shapes.Add(box);

        BodyInertia boxInertia = box.ComputeInertia(1.0f);
        BodyDescription description = BodyDescription.CreateDynamic(new Vector3(0, 5, 0), boxInertia, boxShapeIndex, 0.01f);
        BodyHandle bodyHandle = simulation.Bodies.Add(description);

        Box ground = new Box(100, 1, 100);
        TypedIndex groundShapeIndex = simulation.Shapes.Add(ground);
        StaticDescription groundDescription = new StaticDescription(new Vector3(0, -0.5f, 0), groundShapeIndex);
        simulation.Statics.Add(groundDescription);

        const double deltaTime = 1.0 / 60.0;
        for (int i = 0; i < 300; i++)
        {
            physics.Update(deltaTime);
        }

        BodyReference body = simulation.Bodies[bodyHandle];
        float finalY = body.Pose.Position.Y;
        float finalVelocityY = body.Velocity.Linear.Y;
        
        Assert.InRange(finalY, 0.45f, 0.55f);
        Assert.InRange(finalVelocityY, -0.05f, 0.05f);
    }
}