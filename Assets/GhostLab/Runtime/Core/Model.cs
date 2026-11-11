using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace GhostLab
{
    public readonly struct Point
    {
        public readonly double X, Y;
        public Point(double x, double y) { X = x; Y = y; }
        public double Length => Math.Sqrt(X * X + Y * Y);
        public static Point operator +(Point a, Point b) => new Point(a.X + b.X, a.Y + b.Y);
        public static Point operator -(Point a, Point b) => new Point(a.X - b.X, a.Y - b.Y);
        public static Point operator *(Point a, double b) => new Point(a.X * b, a.Y * b);
        public static double Dot(Point a, Point b) => a.X * b.X + a.Y * b.Y;
        public static Point Lerp(Point a, Point b, double t) => a + (b - a) * t;
        public static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }

    public readonly struct Box
    {
        public readonly Point Center, Half;
        public Box(double x, double y, double halfX, double halfY)
        { Center = new Point(x, y); Half = new Point(halfX, halfY); }
    }

    public sealed class RobotDefinition
    {
        public const string Id = "demo_arm";
        public const string Version = "1";
        public readonly double ShoulderHeight, UpperLength, ForeLength, ToolLength;
        public readonly double LinkRadius = .016, ToolRadius = .008, BaseRadius = .025;
        public readonly double ShoulderMin = -.65, ShoulderMax = 2.6;
        public readonly double ElbowMin = -2.8, ElbowMax = -.08;
        public readonly double WristMin = -2.9, WristMax = 2.9;
        public readonly double MaxJointSpeed = 3.5;
        public RobotDefinition(double upperLength = .29, double foreLength = .28)
        {
            if (!Point.Finite(upperLength) || !Point.Finite(foreLength) || upperLength <= 0 || foreLength <= 0)
                throw new ArgumentOutOfRangeException(nameof(upperLength));
            ShoulderHeight = .09; UpperLength = upperLength;
            ForeLength = foreLength; ToolLength = .06;
        }
        public Point Shoulder => new Point(0, ShoulderHeight);
    }

    public sealed class TaskDefinition
    {
        public const string Version = "1";
        public readonly string Id, Title;
        public readonly Box Obstacle;
        public readonly Box PickPad = new Box(.22, .012, .035, .012);
        public readonly Box PlacePad = new Box(.48, .012, .035, .012);
        public readonly double PayloadHalf = .015, AttachmentDrop = .025;
        public readonly double InitialHeight = .10, MinHeight = .08, MaxHeight = .58;
        public readonly double GoalTolerance = .002;
        public TaskDefinition(string id = "lift_over", double obstacleTop = .11)
        {
            if (!Point.Finite(obstacleTop) || obstacleTop <= 0) throw new ArgumentOutOfRangeException(nameof(obstacleTop));
            Id = id; Title = id == "lift_over" ? "Lift Over" : "Higher Obstacle";
            Obstacle = new Box(.35, obstacleTop / 2, .023, obstacleTop / 2);
        }
        public Point PickPayload => new Point(PickPad.Center.X, .039);
        public Point GoalPayload => new Point(PlacePad.Center.X, .039);
        public Point PickTcp => PickPayload + new Point(0, AttachmentDrop);
        public Point PlaceTcp => GoalPayload + new Point(0, AttachmentDrop);
        public static TaskDefinition Preset(int index) =>
            index == 0 ? new TaskDefinition() : new TaskDefinition("higher_obstacle", .16);
    }

    public enum CheckResult { Pending, Pass, Blocked, Unreachable, JointLimit, Discontinuous, Unknown }
    public enum Phase { Approach, Close, Lift, Transfer, Lower, Open, Retreat }
    public enum WorkState { Editing, Checking, Previewing, Paused, Completed }

    public readonly struct Pose
    {
        public readonly Point Shoulder, Elbow, Wrist, Tcp, Payload;
        public readonly double Q1, Q2, Q3;
        public readonly double Grip;
        public readonly Phase Phase;
        public readonly bool Attached, Released;
        public readonly CheckResult Result;
        public Pose(Point shoulder, Point elbow, Point wrist, Point tcp, Point payload,
            double q1, double q2, double q3, Phase phase, bool attached, bool released, CheckResult result, double grip = 0)
        {
            Shoulder = shoulder; Elbow = elbow; Wrist = wrist; Tcp = tcp; Payload = payload;
            Q1 = q1; Q2 = q2; Q3 = q3; Phase = phase;
            Attached = attached; Released = released; Result = result;
            Grip = grip;
        }
    }

    public sealed class CompiledTrajectory
    {
        public const string EvaluatorVersion = "cartesian-smoothstep-analytic-elbow-negative-1";
        public readonly RobotDefinition Robot;
        public readonly TaskDefinition Task;
        public readonly long Revision;
        public readonly double Height;
        public readonly string Fingerprint;
        public const double Duration = 10.5, AttachTime = 2, ReleaseTime = 9;
        static readonly double[] Ends = { 1.5, 2, 4, 6.5, 8.5, 9, 10.5 };
        public static double PhaseStart(int phase) => phase == 0 ? 0 : Ends[phase - 1];
        public static double PhaseEnd(int phase) => Ends[phase];

        public CompiledTrajectory(RobotDefinition robot, TaskDefinition task, double height, long revision)
        {
            if (!Point.Finite(height)) throw new ArgumentException("Height must be finite.");
            Robot = robot; Task = task; Height = height; Revision = revision;
            // Every model, task and validation field used by evaluation is covered.
            var data = string.Join("|", RobotDefinition.Id, RobotDefinition.Version, TaskDefinition.Version,
                task.Id, EvaluatorVersion, TrajectoryValidator.Version, TrajectoryValidator.MaxEvaluations,
                TrajectoryValidator.MinInterval.ToString("R", CultureInfo.InvariantCulture));
            double[] values = { height, robot.ShoulderHeight, robot.UpperLength, robot.ForeLength,
                robot.ToolLength, robot.LinkRadius, robot.ToolRadius, robot.BaseRadius,
                robot.ShoulderMin, robot.ShoulderMax, robot.ElbowMin, robot.ElbowMax,
                robot.WristMin, robot.WristMax, robot.MaxJointSpeed,
                task.Obstacle.Center.X, task.Obstacle.Center.Y, task.Obstacle.Half.X, task.Obstacle.Half.Y,
                task.PickPad.Center.X, task.PickPad.Center.Y, task.PickPad.Half.X, task.PickPad.Half.Y,
                task.PlacePad.Center.X, task.PlacePad.Center.Y, task.PlacePad.Half.X, task.PlacePad.Half.Y,
                task.PayloadHalf, task.AttachmentDrop, task.GoalTolerance, task.MinHeight, task.MaxHeight,
                task.PickTcp.X, task.PickTcp.Y, task.PlaceTcp.X, task.PlaceTcp.Y,
                1.5, 2, 4, 6.5, 8.5, 9, Duration, .08, -.5 * Math.PI,
                .025, .012, .004, .011 };
            foreach (double value in values) data += "|" + value.ToString("R", CultureInfo.InvariantCulture);
            using (var hash = SHA256.Create())
                Fingerprint = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(data))).Replace("-", "");
        }

        public void Segment(int index, out Point start, out Point end)
        {
            Point pick = Task.PickTcp, place = Task.PlaceTcp;
            switch ((Phase)index)
            {
                case Phase.Approach: start = pick + new Point(0, .08); end = pick; return;
                case Phase.Close: start = end = pick; return;
                case Phase.Lift: start = pick; end = new Point(pick.X, Height); return;
                case Phase.Transfer: start = new Point(pick.X, Height); end = new Point(place.X, Height); return;
                case Phase.Lower: start = new Point(place.X, Height); end = place; return;
                case Phase.Open: start = end = place; return;
                default: start = place; end = place + new Point(0, .08); return;
            }
        }

        public Point CartesianAt(double time, out int phase)
        {
            time = Math.Max(0, Math.Min(Duration, time));
            phase = 0;
            while (phase < 6 && time >= Ends[phase]) phase++;
            Segment(phase, out Point start, out Point end);
            double u = (time - PhaseStart(phase)) / (Ends[phase] - PhaseStart(phase));
            return Point.Lerp(start, end, u * u * (3 - 2 * u));
        }

        public Pose EvaluateAt(double time)
        {
            Point target = CartesianAt(time, out int phase);
            Pose arm = Solve(target, (Phase)phase);
            bool attached = time >= AttachTime && time < ReleaseTime;
            bool released = time >= ReleaseTime;
            Point payload = Task.PickPayload;
            if (attached) payload = arm.Tcp + new Point(0, -Task.AttachmentDrop);
            if (released)
            {
                // Detach from the evaluated TCP, never assign the goal to the payload.
                Pose release = Solve(CartesianAt(ReleaseTime, out _), Phase.Open);
                payload = release.Tcp + new Point(0, -Task.AttachmentDrop);
            }
            double closing = Math.Max(0, Math.Min(1, (time-1.5)/.5));
            double opening = Math.Max(0, Math.Min(1, (time-8.5)/.5));
            double grip = closing*closing*(3-2*closing) - opening*opening*(3-2*opening);
            return new Pose(arm.Shoulder, arm.Elbow, arm.Wrist, arm.Tcp, payload,
                arm.Q1, arm.Q2, arm.Q3, (Phase)phase, attached, released, arm.Result, grip);
        }

        public Pose Solve(Point tcp, Phase phase = Phase.Approach)
        {
            Point shoulder = Robot.Shoulder;
            Point wrist = tcp + new Point(0, Robot.ToolLength);
            Point relative = wrist - shoulder;
            double l1 = Robot.UpperLength, l2 = Robot.ForeLength;
            double cosine = (Point.Dot(relative, relative) - l1 * l1 - l2 * l2) / (2 * l1 * l2);
            if (!Point.Finite(cosine) || cosine < -1 || cosine > 1)
                return new Pose(shoulder, shoulder, wrist, tcp, default, 0, 0, 0, phase, false, false, CheckResult.Unreachable);
            double q2 = -Math.Acos(cosine);
            double q1 = Math.Atan2(relative.Y, relative.X) - Math.Atan2(l2 * Math.Sin(q2), l1 + l2 * Math.Cos(q2));
            double q3 = -Math.PI / 2 - q1 - q2;
            Point elbow = shoulder + new Point(l1 * Math.Cos(q1), l1 * Math.Sin(q1));
            Point fkWrist = elbow + new Point(l2 * Math.Cos(q1 + q2), l2 * Math.Sin(q1 + q2));
            Point fkTcp = fkWrist + new Point(Robot.ToolLength * Math.Cos(q1 + q2 + q3),
                Robot.ToolLength * Math.Sin(q1 + q2 + q3));
            bool withinLimits = q1 >= Robot.ShoulderMin && q1 <= Robot.ShoulderMax &&
                q2 >= Robot.ElbowMin && q2 <= Robot.ElbowMax && q3 >= Robot.WristMin && q3 <= Robot.WristMax;
            return new Pose(shoulder, elbow, fkWrist, fkTcp, default, q1, q2, q3, phase, false, false,
                withinLimits ? CheckResult.Pass : CheckResult.JointLimit);
        }
    }
}
