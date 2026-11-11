using System;
using System.Collections.Generic;

namespace GhostLab
{
    [Serializable]
    public sealed class LiveJointFrame
    {
        public int? protocolVersion;
        public string observerId, kind, robotId, sessionId, clockDomain;
        public string profileId, modelHash, mappingId, calibrationId, jointSchema;
        public long? poll, sequence;
        public double? readStartMonotonicSeconds, robotMonotonicSeconds, ageSeconds, gripperPercent;
        public bool? valid, mappingVerified;
        public double[] qMeasRad;
        public string[] outsideRangeJoints;
        public int? gripperTicks;
    }

    public enum LiveStatus { Disconnected, Waiting, Live, Stale, Unavailable, ProfileMismatch, OutsideRange }

    // Stores only the most recent accepted pose. A frozen pose never drives an edit or a motor.
    public sealed class LiveMonitor
    {
        public const string JointSchema = "so101.arm5.rad.gripperPercent.v1";
        static readonly string[] ChannelNames = { "shoulder_pan", "shoulder_lift", "elbow_flex", "wrist_flex", "wrist_roll", "gripper" };
        static readonly string[] Labels = { "Pan", "Lift", "Elbow", "Wrist", "Roll", "Gripper" };
        readonly string robotId, profileId, modelHash, mappingId, calibrationId;
        readonly double staleSeconds;
        readonly Queue<string> retiredSessions = new Queue<string>();
        string observer, clock;
        long lastPoll;
        double sourceTime, freshUntil;
        LiveStatus status = LiveStatus.Disconnected;
        public string SessionId { get; private set; }
        public long Sequence { get; private set; }
        public long SkippedSequences { get; private set; }
        public long Accepted { get; private set; }
        public double[] Measured { get; private set; }
        public double? GripperPercent { get; private set; }
        public int? GripperTicks { get; private set; }
        int outsideMask;
        public string RangeLabel { get; private set; } = "";
        public string ChannelLabel(int i) => (outsideMask & (1 << i)) == 0 ? Labels[i] : Labels[i] + "*";

        public LiveMonitor(string robot, string profile, string geometry, string mapping, string calibration, double stale)
        {
            robotId = robot; profileId = profile; modelHash = geometry; mappingId = mapping; calibrationId = calibration;
            if (!Point.Finite(stale) || stale <= 0) throw new ArgumentOutOfRangeException(nameof(stale));
            staleSeconds = stale;
        }
        public void Begin(string observerId)
        {
            observer = observerId;
            lastPoll = Sequence = SkippedSequences = Accepted = 0;
            SessionId = clock = null;
            Measured = null; retiredSessions.Clear(); freshUntil = 0;
            GripperPercent = null; GripperTicks = null; outsideMask = 0; RangeLabel = "";
            status = LiveStatus.Waiting;
        }
        public void Disconnect() { observer = null; status = LiveStatus.Disconnected; }
        public LiveStatus Status(double now) => (status == LiveStatus.Live || status == LiveStatus.OutsideRange) &&
            now >= freshUntil ? LiveStatus.Stale : status;

        public bool Receive(LiveJointFrame frame, long expectedPoll, double receivedAt, double roundTrip, double processedAt)
        {
            if (observer == null || frame == null || frame.protocolVersion != 1 || frame.observerId != observer ||
                frame.poll != expectedPoll || expectedPoll <= lastPoll || !Point.Finite(receivedAt) ||
                !Point.Finite(roundTrip) || roundTrip < 0 || !Point.Finite(processedAt) || processedAt < receivedAt) return false;
            lastPoll = expectedPoll;
            if (frame.kind == "waiting" || frame.kind == "unavailable")
            {
                status = frame.kind == "unavailable" ? LiveStatus.Unavailable : (Measured == null ? LiveStatus.Waiting : LiveStatus.Stale);
                return false;
            }
            bool outside = frame.kind == "measured_outside_range";
            if ((!outside && frame.kind != "measured") || frame.valid != true) return false;
            if (frame.robotId != robotId || frame.profileId != profileId || frame.modelHash != modelHash ||
                frame.mappingId != mappingId || frame.calibrationId != calibrationId || frame.jointSchema != JointSchema ||
                frame.mappingVerified != false)
            { status = LiveStatus.ProfileMismatch; return false; }
            if (!Guid.TryParseExact(frame.sessionId,"N",out _) || string.IsNullOrWhiteSpace(frame.clockDomain) ||
                !frame.sequence.HasValue || frame.sequence <= 0 || !Finite(frame.readStartMonotonicSeconds) ||
                !Finite(frame.robotMonotonicSeconds) || frame.readStartMonotonicSeconds > frame.robotMonotonicSeconds ||
                !Finite(frame.ageSeconds) || frame.ageSeconds < 0 || frame.qMeasRad == null || frame.qMeasRad.Length != 5)
                return false;
            int mask = ReadRangeMask(frame.outsideRangeJoints);
            if (mask < 0 || outside != (mask != 0)) return false;
            if ((mask & (1 << 5)) != 0)
            {
                if (frame.gripperPercent.HasValue || !frame.gripperTicks.HasValue || frame.gripperTicks < 0 || frame.gripperTicks > 4095)
                    return false;
            }
            else if (frame.gripperTicks.HasValue || !Finite(frame.gripperPercent) || frame.gripperPercent < 0 || frame.gripperPercent > 100)
                return false;
            foreach (double angle in frame.qMeasRad) if (!Point.Finite(angle)) return false;
            double sourceSpan = frame.robotMonotonicSeconds.Value - frame.readStartMonotonicSeconds.Value;
            double ageBound = frame.ageSeconds.Value + sourceSpan + roundTrip;
            if (ageBound + processedAt-receivedAt >= staleSeconds) { status = LiveStatus.Stale; return false; }
            if (frame.sessionId == SessionId)
            {
                if (frame.clockDomain != clock || frame.sequence <= Sequence || frame.robotMonotonicSeconds <= sourceTime) return false;
                SkippedSequences += frame.sequence.Value - Sequence - 1;
            }
            else
            {
                if (retiredSessions.Contains(frame.sessionId)) return false;
                if (SessionId != null) { retiredSessions.Enqueue(SessionId); if (retiredSessions.Count > 16) retiredSessions.Dequeue(); }
                SessionId = frame.sessionId; clock = frame.clockDomain;
            }
            Sequence = frame.sequence.Value; sourceTime = frame.robotMonotonicSeconds.Value;
            Measured = (double[])frame.qMeasRad.Clone(); GripperPercent = frame.gripperPercent; GripperTicks = frame.gripperTicks;
            if (outsideMask != mask)
            {
                outsideMask = mask;
                var reported = frame.outsideRangeJoints;
                RangeLabel = mask == 0 ? "" : Labels[Array.IndexOf(ChannelNames,reported[0])];
                if (mask != 0 && reported.Length > 1) RangeLabel += " +" + (reported.Length - 1);
            }
            freshUntil = receivedAt + staleSeconds - ageBound;
            status = outside ? LiveStatus.OutsideRange : LiveStatus.Live;
            Accepted++;
            return true;
        }
        static int ReadRangeMask(string[] names)
        {
            int mask = 0;
            if (names == null) return mask;
            foreach (string name in names)
            {
                int index = Array.IndexOf(ChannelNames,name);
                if (index < 0 || (mask & (1 << index)) != 0) return -1;
                mask |= 1 << index;
            }
            return mask;
        }
        static bool Finite(double? value) => value.HasValue && Point.Finite(value.Value);
    }
}
