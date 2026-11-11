using System;
using NUnit.Framework;
using UnityEngine;

namespace GhostLab.Tests
{
    public sealed class RecordedCoordinatesTests
    {
        [Test]
        public void RosBasisMapsForwardLeftUpAndChangesHandedness()
        {
            Vector3 x = RecordedRobotView.RosVector(new[] { 1.0, 0.0, 0.0 });
            Vector3 y = RecordedRobotView.RosVector(new[] { 0.0, 1.0, 0.0 });
            Vector3 z = RecordedRobotView.RosVector(new[] { 0.0, 0.0, 1.0 });
            AssertVector(x, Vector3.forward);
            AssertVector(y, Vector3.left);
            AssertVector(z, Vector3.up);
            AssertVector(Vector3.Cross(x, y), -z);
            double[] original = { .13, -.24, .35 };
            Vector3 mapped = RecordedRobotView.RosVector(original);
            // Inverse C maps Unity (right, up, forward) to ROS (forward, left, up).
            Assert.That(mapped.z, Is.EqualTo(original[0]).Within(1e-7));
            Assert.That(-mapped.x, Is.EqualTo(original[1]).Within(1e-7));
            Assert.That(mapped.y, Is.EqualTo(original[2]).Within(1e-7));
        }

        [TestCase(0, 0, 0)]
        [TestCase(.5, -.7, 1.2)]
        [TestCase(1.570796326794897, 0, 0)]
        [TestCase(0, 1.570796326794897, 0)]
        [TestCase(0, 0, 1.570796326794897)]
        public void UrdfRpyConjugationMatchesIndependentRosMatrix(double roll, double pitch, double yaw)
        {
            double[] rpy = { roll, pitch, yaw };
            double[][] points = { new[] { 1.0, 0.0, 0.0 }, new[] { 0.0, 1.0, 0.0 },
                new[] { 0.0, 0.0, 1.0 }, new[] { .11, -.27, .43 } };
            foreach (double[] point in points)
            {
                Vector3 expected = RecordedRobotView.RosVector(RotateRpy(point, rpy));
                Vector3 actual = RecordedRobotView.RosRotation(rpy) * RecordedRobotView.RosVector(point);
                AssertVector(actual, expected);
            }
        }

        [TestCase(.6, 1, 0, 0)]
        [TestCase(-.8, 0, 1, 0)]
        [TestCase(1.1, 0, 0, 1)]
        [TestCase(.7, 2, -3, 4)]
        public void JointRotationUsesLocalAxisBeforeOriginAndCorrectReflectionSign(double angle, double x, double y, double z)
        {
            double[] origin = { .31, -.62, .47 }, axis = { x, y, z }, point = { .19, -.23, .37 };
            double[] rotated = RotateRpy(Rodrigues(point, axis, angle), origin);
            Vector3 expected = RecordedRobotView.RosVector(rotated);
            Vector3 actual = RecordedRobotView.RosJointRotation(origin, axis, angle) * RecordedRobotView.RosVector(point);
            AssertVector(actual, expected);
        }

        [Test] public void JawDisplayUsesMeasuredAnchorsAndKeepsOutOfRangeTicksBounded()
        {
            const double lower=-.174533,upper=1.74533;
            Assert.That(RecordedRobotView.JawRadians(1.09,null,lower,upper),Is.EqualTo(lower).Within(1e-7));
            Assert.That(RecordedRobotView.JawRadians(31.93,null,lower,upper),Is.EqualTo(.778).Within(1e-7));
            Assert.That(RecordedRobotView.JawRadians(72.9,null,lower,upper),Is.GreaterThan(.778).And.LessThan(upper));
            Assert.That(RecordedRobotView.JawRadians(null,2018,lower,upper),Is.EqualTo(lower));
            Assert.That(RecordedRobotView.JawRadians(null,3320,lower,upper),Is.EqualTo(upper));
        }
        static double[] RotateRpy(double[] point, double[] rpy)
        {
            double cx = Math.Cos(rpy[0]), sx = Math.Sin(rpy[0]);
            double x = point[0], y = cx * point[1] - sx * point[2], z = sx * point[1] + cx * point[2];
            double cy = Math.Cos(rpy[1]), sy = Math.Sin(rpy[1]);
            double x2 = cy * x + sy * z, y2 = y, z2 = -sy * x + cy * z;
            double cz = Math.Cos(rpy[2]), sz = Math.Sin(rpy[2]);
            return new[] { cz * x2 - sz * y2, sz * x2 + cz * y2, z2 };
        }

        static double[] Rodrigues(double[] point, double[] axis, double angle)
        {
            double norm = Math.Sqrt(axis[0] * axis[0] + axis[1] * axis[1] + axis[2] * axis[2]);
            double x = axis[0] / norm, y = axis[1] / norm, z = axis[2] / norm;
            double dot = x * point[0] + y * point[1] + z * point[2];
            double c = Math.Cos(angle), s = Math.Sin(angle), d = 1 - c;
            return new[] {
                point[0] * c + (y * point[2] - z * point[1]) * s + x * dot * d,
                point[1] * c + (z * point[0] - x * point[2]) * s + y * dot * d,
                point[2] * c + (x * point[1] - y * point[0]) * s + z * dot * d
            };
        }

        static void AssertVector(Vector3 actual, Vector3 expected)
        { Assert.That((actual - expected).magnitude, Is.LessThan(2e-5f)); }
    }
}
