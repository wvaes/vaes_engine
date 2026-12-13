using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection.CollisionTasks;
using BepuUtilities;

namespace VAES.Core.Physics;

public static class BoxOverlap
{
    public static bool Intersects(
        Box boxA, RigidPose poseA,
        Box boxB, RigidPose poseB)
    {
        BoxWide a = new();
        BoxWide b = new();

        a.Broadcast(boxA);
        b.Broadcast(boxB);

        Vector3Wide.Broadcast(
            poseB.Position - poseA.Position,
            out Vector3Wide offset);

        QuaternionWide.Broadcast(
            poseA.Orientation, out QuaternionWide orientationA);

        QuaternionWide.Broadcast(
            poseB.Orientation, out QuaternionWide orientationB);

        Vector<float> margin = Vector<float>.Zero;

        BoxPairTester tester = new();

        tester.Test(
            ref a, ref b, ref margin,
            ref offset, ref orientationA, ref orientationB,
            1, out var manifold);

        return (manifold.Contact0Exists[0] != 0 && manifold.Depth0[0] > 0)
               || (manifold.Contact1Exists[0] != 0 && manifold.Depth1[0] > 0)
               || (manifold.Contact2Exists[0] != 0 && manifold.Depth2[0] > 0)
               || (manifold.Contact3Exists[0] != 0 && manifold.Depth3[0] > 0);
    }
}