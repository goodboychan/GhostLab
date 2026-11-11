using System;
using System.Threading;

namespace GhostLab
{
    public sealed class ValidationReport
    {
        public readonly long Revision;
        public readonly string Fingerprint, Reason;
        public readonly CheckResult Result;
        public readonly double FirstIssueTime;
        public readonly int Evaluations;
        public ValidationReport(CompiledTrajectory plan, CheckResult result, double time, string reason, int evaluations)
        { Revision = plan.Revision; Fingerprint = plan.Fingerprint; Result = result; FirstIssueTime = time; Reason = reason; Evaluations = evaluations; }
        public bool Matches(CompiledTrajectory plan) => plan != null && Revision == plan.Revision && Fingerprint == plan.Fingerprint;
    }

    public sealed class TrajectoryValidator
    {
        public const string Version = "planar-capsule-box-lipschitz-sweep-1";
        public const int MaxEvaluations = 32000;
        public const double MinInterval = .0002;
        readonly CompiledTrajectory plan;
        readonly CancellationToken cancellation;
        readonly int budget;
        int evaluations;
        ValidationReport issue;
        ValidationReport unresolved;

        public TrajectoryValidator(CompiledTrajectory plan, CancellationToken cancellation = default, int budget = MaxEvaluations)
        { this.plan = plan; this.cancellation = cancellation; this.budget = budget; }

        public ValidationReport Run()
        {
            if (plan.Height < plan.Task.MinHeight || plan.Height > plan.Task.MaxHeight)
                return Fail(CheckResult.Unknown, 0, "Height outside editing range");
            for (int phase = 0; phase < 7; phase++)
            {
                Pose waypoint = plan.EvaluateAt(CompiledTrajectory.PhaseEnd(phase));
                if (waypoint.Result != CheckResult.Pass)
                    return Fail(waypoint.Result, CompiledTrajectory.PhaseEnd(phase), "Path waypoint violates kinematics");
            }
            for (int phase = 0; phase < 7; phase++)
                if (!CheckInterval(CompiledTrajectory.PhaseStart(phase), CompiledTrajectory.PhaseEnd(phase), phase))
                    return issue;
            return unresolved ?? new ValidationReport(plan, CheckResult.Pass, CompiledTrajectory.Duration, "Declared model checks passed", evaluations);
        }

        bool CheckInterval(double start, double end, int phase)
        {
            if (cancellation.IsCancellationRequested || evaluations + 3 > budget)
            { Fail(CheckResult.Unknown, start, "Validation cancelled or budget exhausted"); return false; }
            double middle = (start + end) / 2;
            Pose a = plan.EvaluateAt(start), m = plan.EvaluateAt(middle), b = plan.EvaluateAt(end);
            evaluations += 3;
            if (a.Result != CheckResult.Pass)
            { Fail(a.Result, start, a.Result == CheckResult.Unreachable ? "Out of reach" : "Joint limit"); return false; }
            double clearance = Clearance(a, out string contact);
            if (clearance < -1e-9)
            { Fail(CheckResult.Blocked, start, contact); return false; }
            double dt = end - start;
            bool validEnd = m.Result == CheckResult.Pass && b.Result == CheckResult.Pass;
            double speed = MotionBound(start, end, phase, out double jointRate);
            bool jointsCertified = JointMargins(a) > jointRate * dt;
            if (validEnd && jointsCertified && jointRate <= plan.Robot.MaxJointSpeed &&
                clearance > 2 * speed * dt + 1e-7)
                return true;
            if (dt <= MinInterval)
            {
                if (!validEnd)
                { Fail(m.Result != CheckResult.Pass ? m.Result : b.Result, middle, "IK or joint limit inside segment"); return false; }
                double middleClearance = Clearance(m, out string middleContact);
                double endClearance = Clearance(b, out string endContact);
                if (middleClearance < -1e-9 || endClearance < -1e-9)
                { Fail(CheckResult.Blocked, middleClearance < -1e-9 ? middle : end, middleClearance < -1e-9 ? middleContact : endContact); return false; }
                double observedRate = Math.Max(Math.Abs(b.Q1 - a.Q1), Math.Max(Math.Abs(b.Q2 - a.Q2), Math.Abs(b.Q3 - a.Q3))) / dt;
                if (observedRate > plan.Robot.MaxJointSpeed + 1e-6)
                { Fail(CheckResult.Discontinuous, start, "Joint speed limit"); return false; }
                if (unresolved == null)
                    unresolved = new ValidationReport(plan, CheckResult.Unknown, start, "Continuous interval could not be certified", evaluations);
                // Continue looking for a concrete collision. Unresolved intervals can never produce Pass.
                return true;
            }
            // Chronological subdivision identifies the first issue, including between waypoints.
            return CheckInterval(start, middle, phase) && CheckInterval(middle, end, phase);
        }

        ValidationReport Fail(CheckResult result, double time, string reason)
        {
            issue = new ValidationReport(plan, result, time, reason, evaluations);
            return issue;
        }

        double JointMargins(Pose pose)
        {
            var r = plan.Robot;
            return Math.Min(Math.Min(pose.Q1 - r.ShoulderMin, r.ShoulderMax - pose.Q1),
                Math.Min(Math.Min(pose.Q2 - r.ElbowMin, r.ElbowMax - pose.Q2),
                    Math.Min(pose.Q3 - r.WristMin, r.WristMax - pose.Q3)));
        }

        double MotionBound(double start, double end, int phase, out double jointRate)
        {
            var r = plan.Robot;
            plan.Segment(phase, out Point from, out Point to);
            double length = (to - from).Length;
            if (length < 1e-12)
            {
                jointRate = 0;
                return phase == (int)Phase.Close || phase == (int)Phase.Open ? .013*1.5/.5 : 0;
            }
            double duration = CompiledTrajectory.PhaseEnd(phase) - CompiledTrajectory.PhaseStart(phase);
            double u0 = (start - CompiledTrajectory.PhaseStart(phase)) / duration;
            double u1 = (end - CompiledTrajectory.PhaseStart(phase)) / duration;
            double peakU = Math.Max(u0, Math.Min(.5, u1));
            double velocity = length / duration * 6 * peakU * (1 - peakU);
            Point a = plan.CartesianAt(start, out _) + new Point(0, r.ToolLength) - r.Shoulder;
            Point b = plan.CartesianAt(end, out _) + new Point(0, r.ToolLength) - r.Shoulder;
            double rMin = DistanceToSegment(default, a, b), rMax = Math.Max(a.Length, b.Length);
            double c0 = (rMin * rMin - r.UpperLength * r.UpperLength - r.ForeLength * r.ForeLength) / (2 * r.UpperLength * r.ForeLength);
            double c1 = (rMax * rMax - r.UpperLength * r.UpperLength - r.ForeLength * r.ForeLength) / (2 * r.UpperLength * r.ForeLength);
            double cosine = Math.Max(Math.Abs(c0), Math.Abs(c1));
            if (cosine >= 1 || rMin <= 1e-6) { jointRate = double.PositiveInfinity; return double.PositiveInfinity; }
            double q2 = rMax * velocity / (r.UpperLength * r.ForeLength * Math.Sqrt(1 - cosine * cosine));
            double q1 = velocity / rMin + r.ForeLength * (r.UpperLength + r.ForeLength) / (rMin * rMin) * q2;
            jointRate = q1 + q2; // Also bounds q3 because tool pitch is fixed.
            return Math.Max(velocity, r.UpperLength * q1);
        }

        readonly struct Capsule
        {
            public readonly Point A, B;
            public readonly double Radius;
            public readonly string Name;
            public Capsule(Point a, Point b, double radius, string name) { A = a; B = b; Radius = radius; Name = name; }
        }

        double Clearance(Pose pose, out string contact)
        {
            var r = plan.Robot;
            var t = plan.Task;
            double jawGap = .025 - .013*pose.Grip;
            Capsule[] links = {
                new Capsule(new Point(0,.025), r.Shoulder, r.BaseRadius, "Base"),
                new Capsule(pose.Shoulder, pose.Elbow, r.LinkRadius, "Upper arm"),
                new Capsule(pose.Elbow, pose.Wrist, r.LinkRadius, "Forearm"),
                new Capsule(pose.Wrist, pose.Tcp, r.ToolRadius, "Tool"),
                new Capsule(pose.Tcp+new Point(-jawGap,-.004), pose.Tcp+new Point(jawGap,-.004), .011, "Gripper jaws")
            };
            Box[] obstacles = { t.Obstacle, t.PickPad, t.PlacePad };
            string[] names = { "obstacle", "pick pad", "place pad" };
            double best = double.PositiveInfinity;
            string reason = "";
            for (int i = 0; i < links.Length; i++)
            {
                Capsule link = links[i];
                for (int j = 0; j < obstacles.Length; j++)
                    Consider(SegmentBoxDistance(link.A, link.B, obstacles[j]) - link.Radius,
                        link.Name + " touches " + names[j], ref best, ref reason);
                if (i != 0) // The fixed base is bolted to the tabletop.
                    Consider(Math.Min(link.A.Y, link.B.Y) - link.Radius, link.Name + " touches table", ref best, ref reason);
            }
            // Explicit non-adjacent capsule pairs. Adjacent links share intended joints.
            int[,] pairs = { { 0, 2 }, { 0, 3 }, { 1, 3 }, { 0, 4 }, { 1, 4 }, { 2, 4 } };
            for (int i = 0; i < pairs.GetLength(0); i++)
            {
                Capsule a = links[pairs[i, 0]], b = links[pairs[i, 1]];
                Consider(SegmentDistance(a.A, a.B, b.A, b.B) - a.Radius - b.Radius,
                    a.Name + " touches " + b.Name, ref best, ref reason);
            }
            Box payload = new Box(pose.Payload.X, pose.Payload.Y, t.PayloadHalf, t.PayloadHalf);
            for (int i = 0; i < obstacles.Length; i++)
            {
                // Intended support contacts during approach/separation and placement/retreat.
                bool supportContact = i == 1 && pose.Phase <= Phase.Lift ||
                    i == 2 && pose.Phase >= Phase.Lower;
                if (!supportContact)
                    Consider(BoxDistance(payload, obstacles[i]), "Payload touches " + names[i], ref best, ref reason);
            }
            Consider(pose.Payload.Y - t.PayloadHalf, "Payload touches table", ref best, ref reason);
            for (int i = 0; i < links.Length; i++)
            {
                bool graspContact = pose.Phase >= Phase.Close && pose.Phase <= Phase.Open ||
                    pose.Phase == Phase.Approach && (pose.Tcp-t.PickTcp).Length < .035 ||
                    pose.Phase == Phase.Retreat && (pose.Tcp-t.PlaceTcp).Length < .035;
                if (i >= 3 && graspContact) continue;
                Consider(SegmentBoxDistance(links[i].A, links[i].B, payload) - links[i].Radius,
                    links[i].Name + " touches payload", ref best, ref reason);
            }
            contact = reason;
            return best;
        }

        static void Consider(double clearance, string name, ref double best, ref string reason)
        { if (clearance < best) { best = clearance; reason = name; } }

        public static double DistanceToSegment(Point p, Point a, Point b)
        {
            Point d = b - a;
            double square = Point.Dot(d, d);
            double u = square < 1e-20 ? 0 : Math.Max(0, Math.Min(1, Point.Dot(p - a, d) / square));
            return (p - Point.Lerp(a, b, u)).Length;
        }
        static double Cross(Point a, Point b) => a.X * b.Y - a.Y * b.X;
        public static double SegmentDistance(Point a, Point b, Point c, Point d)
        {
            Point ab = b - a, cd = d - c;
            double determinant = Cross(ab, cd);
            if (Math.Abs(determinant) > 1e-15)
            {
                double u = Cross(c - a, cd) / determinant, v = Cross(c - a, ab) / determinant;
                if (u >= 0 && u <= 1 && v >= 0 && v <= 1) return 0;
            }
            return Math.Min(Math.Min(DistanceToSegment(a, c, d), DistanceToSegment(b, c, d)),
                Math.Min(DistanceToSegment(c, a, b), DistanceToSegment(d, a, b)));
        }
        public static double SegmentBoxDistance(Point a, Point b, Box box)
        {
            Point min = box.Center - box.Half, max = box.Center + box.Half;
            if (Inside(a, min, max) || Inside(b, min, max)) return 0;
            Point p = new Point(min.X, max.Y), q = new Point(max.X, min.Y);
            return Math.Min(Math.Min(SegmentDistance(a, b, min, p), SegmentDistance(a, b, p, max)),
                Math.Min(SegmentDistance(a, b, max, q), SegmentDistance(a, b, q, min)));
        }
        static bool Inside(Point p, Point min, Point max) => p.X >= min.X && p.X <= max.X && p.Y >= min.Y && p.Y <= max.Y;
        static double BoxDistance(Box a, Box b)
        {
            double dx = Math.Abs(a.Center.X - b.Center.X) - a.Half.X - b.Half.X;
            double dy = Math.Abs(a.Center.Y - b.Center.Y) - a.Half.Y - b.Half.Y;
            if (dx <= 0 && dy <= 0) return Math.Max(dx, dy);
            return Math.Sqrt(Math.Max(0, dx) * Math.Max(0, dx) + Math.Max(0, dy) * Math.Max(0, dy));
        }
    }
}
