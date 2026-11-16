using System;

namespace GhostLab
{
    // This schema describes recorded data, independently of SessionSnapshot's version.
    [Serializable]
    public sealed class RecordedSample
    {
        public double timeSeconds;
        public double[] measuredRadians, targetRadians;
        public double? measuredGripperPercent, targetGripperPercent;
        public bool valid = true, measuredValid = true, targetValid = true;
        public bool breakBefore;
        public long? sourceSequence;
        public string[] outsideRangeJoints;
        public int? gripperTicks;
    }

    [Serializable]
    public sealed class RecordedRun
    {
        public const string Interpolation = "LinearMeasured_HoldTarget";
        public static readonly string[] CanonicalJoints = {
            "shoulder_pan", "shoulder_lift", "elbow_flex", "wrist_flex", "wrist_roll"
        };
        public int schemaVersion;
        public string runId, sourceType, title, robotProfileId, mappingId;
        public string modelHash, calibrationId, targetSemantic, clockDomain;
        public string captureSession, robotId, capturedUtc;
        public string partialReason;
        public string jointUnit, gripperUnit, interpolation;
        public bool mappingVerified;
        public string[] jointNames;
        public double? sourceTimeOriginSeconds;
        public double durationSeconds, maxInterpolationGapSeconds;
        public RecordedSample[] samples;

        public bool IsValid(out string reason)
        {
            reason = "Unsupported or damaged recorded run";
            if (schemaVersion != 1 || (sourceType != "Recorded" && sourceType != "Synthetic") ||
                string.IsNullOrWhiteSpace(runId) || string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(robotProfileId) || string.IsNullOrWhiteSpace(mappingId) ||
                string.IsNullOrWhiteSpace(targetSemantic) || string.IsNullOrWhiteSpace(clockDomain)) return false;
            if (jointUnit != "radians" || gripperUnit != "percent" || interpolation != Interpolation)
            { reason = "Unsupported recorded units or interpolation"; return false; }
            if (jointNames == null || jointNames.Length != CanonicalJoints.Length) return false;
            for (int i = 0; i < jointNames.Length; i++)
                if (jointNames[i] != CanonicalJoints[i])
                { reason = "Recorded joint order does not match the schema"; return false; }
            if (!Finite(durationSeconds) || durationSeconds < 0 || !Finite(maxInterpolationGapSeconds) ||
                maxInterpolationGapSeconds <= 0 || !OptionalFinite(sourceTimeOriginSeconds)) return false;
            if (samples == null || samples.Length == 0 || samples.Length > 1000000) return false;
            bool anyChannel = false;
            for (int i = 0; i < samples.Length; i++)
            {
                RecordedSample sample = samples[i];
                if (sample == null || !Finite(sample.timeSeconds) || sample.timeSeconds < 0 ||
                    (i == 0 && sample.timeSeconds != 0) ||
                    (i > 0 && sample.timeSeconds <= samples[i-1].timeSeconds))
                { reason = "Recorded times must start at zero and increase strictly"; return false; }
                if (!ValidVector(sample.measuredRadians) || !ValidVector(sample.targetRadians) ||
                    !OptionalFinite(sample.measuredGripperPercent) || !OptionalFinite(sample.targetGripperPercent))
                { reason = "Invalid recorded channel values"; return false; }
                anyChannel |= sample.valid &&
                    ((sample.measuredValid && sample.measuredRadians != null) ||
                     (sample.targetValid && sample.targetRadians != null));
            }
            if (!anyChannel || Math.Abs(samples[samples.Length-1].timeSeconds-durationSeconds) > 1e-8)
            { reason = "Recorded duration or available channels are invalid"; return false; }
            reason = "";
            return true;
        }

        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        static bool OptionalFinite(double? value) => !value.HasValue || Finite(value.Value);
        static bool ValidVector(double[] values)
        {
            if (values == null) return true;
            if (values.Length != CanonicalJoints.Length) return false;
            foreach (double value in values) if (!Finite(value)) return false;
            return true;
        }
    }

    public sealed class RecordedPose
    {
        // Arrays belong to this evaluation result; changing them cannot alter the run.
        public double[] MeasuredRadians { get; internal set; }
        public double[] TargetRadians { get; internal set; }
        public double? MeasuredGripperPercent { get; internal set; }
        public double? TargetGripperPercent { get; internal set; }
        public int? GripperTicks { get; internal set; }
        public string[] OutsideRangeJoints { get; internal set; }
        public bool MeasuredValid => MeasuredRadians != null;
        public bool TargetValid => TargetRadians != null;
        public bool IsGap { get; internal set; }
        public bool IsInterpolated { get; internal set; }
        public bool IsClamped { get; internal set; }
        public double TimeSeconds { get; internal set; }
        public double? SourceTimeSeconds { get; internal set; }
        public int LowerSampleIndex { get; internal set; }
        public int UpperSampleIndex { get; internal set; }
    }

    // Contains no connection, robot command, payload attachment or completion logic.
    public sealed class RecordedPlayback
    {
        readonly RecordedSample[] samples;
        readonly double[] times;
        readonly double maximumGap;
        readonly double? origin;
        public string RunId { get; }
        public string Title { get; }
        public string PartialReason { get; }
        public string SourceType { get; }
        public string TargetSemantic { get; }
        public string RobotProfileId { get; }
        public string MappingId { get; }
        public string ModelHash { get; }
        public string CalibrationId { get; }
        public string ClockDomain { get; }
        public bool MappingVerified { get; }
        public bool HasMeasuredChannel { get; }
        public bool HasTargetChannel { get; }
        public double Duration { get; }
        public double Elapsed { get; private set; }
        public double RangeStart { get; private set; }
        public double RangeEnd { get; private set; }
        public double Speed { get; private set; } = 1;
        public bool HasRange => RangeStart != 0 || RangeEnd != Duration;
        public int Count => times.Length;
        public double SampleTime(int index) => times[index];
        public bool StartsNewSpan(int index) => index == 0 || samples[index].breakBefore ||
            !Measured(samples[index-1]) || times[index]-times[index-1]>maximumGap;
        public bool Playing { get; private set; }
        public enum MomentPhase { None, Selected, Replaying, Finished }
        public const double LeadSeconds=.8, TailSeconds=1.2, MomentSpeed=.25;
        public MomentPhase Moment {get;private set;}
        public double MomentTime {get;private set;}
        public bool CrossedMoment {get;private set;}
        public double MomentStart=>Math.Max(RangeStart,MomentTime-LeadSeconds);
        public double MomentEnd=>Math.Min(RangeEnd,MomentTime+TailSeconds);
        public double DisplaySpeed=>Moment==MomentPhase.Replaying?MomentSpeed:Speed;
        public bool Suspended { get; private set; }
        public RecordedPose Current => EvaluateAt(Elapsed);

        public RecordedPlayback(RecordedRun source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!source.IsValid(out string reason)) throw new ArgumentException(reason, nameof(source));
            RunId = source.runId; Title = source.title; PartialReason=source.partialReason; SourceType = source.sourceType;
            TargetSemantic = source.targetSemantic; RobotProfileId = source.robotProfileId;
            MappingId = source.mappingId; ModelHash=source.modelHash; CalibrationId=source.calibrationId; ClockDomain = source.clockDomain;
            // Accepted import rounding must never create a time beyond the final sample.
            MappingVerified = source.mappingVerified; Duration = source.samples[source.samples.Length-1].timeSeconds;
            RangeEnd = Duration;
            maximumGap = source.maxInterpolationGapSeconds; origin = source.sourceTimeOriginSeconds;
            samples = new RecordedSample[source.samples.Length]; times = new double[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                RecordedSample input = source.samples[i];
                samples[i] = new RecordedSample {
                    timeSeconds = input.timeSeconds, measuredRadians = Copy(input.measuredRadians),
                    targetRadians = Copy(input.targetRadians), measuredGripperPercent = input.measuredGripperPercent,
                    targetGripperPercent = input.targetGripperPercent, valid = input.valid,
                    measuredValid = input.measuredValid, targetValid = input.targetValid,
                    breakBefore=input.breakBefore, sourceSequence=input.sourceSequence, gripperTicks=input.gripperTicks,
                    outsideRangeJoints=input.outsideRangeJoints == null ? null : (string[])input.outsideRangeJoints.Clone()
                };
                times[i] = input.timeSeconds;
                HasMeasuredChannel |= input.measuredRadians != null;
                HasTargetChannel |= input.targetRadians != null;
            }
        }

        public bool Play()
        {
            if (Suspended || Duration == 0) return false;
            DismissMoment();
            if (Elapsed < RangeStart || Elapsed >= RangeEnd) Elapsed = RangeStart;
            Playing = true;
            return true;
        }
        public bool SelectMoment(double anchor)
        {
            if(Suspended || !Point.Finite(anchor) || anchor<RangeStart || anchor>RangeEnd)return false;
            Seek(anchor);MomentTime=anchor;Moment=MomentPhase.Selected;return true;
        }
        public bool PlayMoment(double anchor)
        {
            if(!SelectMoment(anchor))return false;
            Elapsed=MomentStart;CrossedMoment=Elapsed>=anchor;
            Moment=MomentPhase.Replaying;Playing=true;return true;
        }
        public void DismissMoment()
        {
            if(Moment==MomentPhase.Replaying)Playing=false;
            Moment=MomentPhase.None;CrossedMoment=false;
        }
        public void Pause() {Playing=false;DismissMoment();}
        public void Seek(double timeSeconds)
        {
            RequireFinite(timeSeconds);
            Elapsed = Math.Max(0, Math.Min(Duration, timeSeconds));
            Pause();
        }
        public void Restart() => Seek(RangeStart);
        public void ToggleSpeed(){DismissMoment();Speed=Speed==1?.25:1;}
        public bool MarkStart()
        {
            if (Elapsed >= Duration) return false;
            Pause(); RangeStart=Elapsed;
            if (RangeStart>=RangeEnd) RangeEnd=Duration;
            return true;
        }
        public bool MarkEnd()
        {
            if (Elapsed<=RangeStart) return false;
            Pause(); RangeEnd=Elapsed; return true;
        }
        public void ClearRange() { DismissMoment();RangeStart=0; RangeEnd=Duration; }
        public void SetSuspended(bool suspended)
        {
            Suspended = suspended;
            if (suspended) Pause();
            // A resumed app remains paused until an explicit Play.
        }
        public void Tick(double deltaSeconds)
        {
            RequireFinite(deltaSeconds);
            if (deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (!Playing || Suspended) return;
            bool replay=Moment==MomentPhase.Replaying;
            double end=replay?MomentEnd:RangeEnd;
            Elapsed = Math.Min(end, Elapsed+deltaSeconds*DisplaySpeed);
            if(replay && Elapsed>=MomentTime)CrossedMoment=true;
            if(Elapsed>=end)
            {
                Playing=false;
                if(replay)Moment=MomentPhase.Finished;
            }
        }

        public RecordedPose EvaluateAt(double timeSeconds)
        {
            RequireFinite(timeSeconds);
            double time = Math.Max(0, Math.Min(Duration, timeSeconds));
            int index = Array.BinarySearch(times, time);
            var pose = new RecordedPose {
                TimeSeconds = time, SourceTimeSeconds = origin.HasValue ? origin.Value+time : (double?)null,
                IsClamped = time != timeSeconds
            };
            if (index >= 0)
            {
                RecordedSample exact = samples[index];
                SetQuality(pose,exact);
                pose.LowerSampleIndex = pose.UpperSampleIndex = index;
                if (Measured(exact))
                { pose.MeasuredRadians = Copy(exact.measuredRadians); pose.MeasuredGripperPercent = exact.measuredGripperPercent; }
                if (Target(exact))
                { pose.TargetRadians = Copy(exact.targetRadians); pose.TargetGripperPercent = exact.targetGripperPercent; }
                pose.IsGap = !exact.valid || (HasMeasuredChannel && !pose.MeasuredValid) ||
                    (HasTargetChannel && !pose.TargetValid);
                return pose;
            }

            int upper = ~index, lower = upper-1;
            pose.LowerSampleIndex = lower; pose.UpperSampleIndex = upper;
            RecordedSample left = samples[lower], right = samples[upper];
            double interval = right.timeSeconds-left.timeSeconds;
            if (interval > maximumGap || right.breakBefore || !left.valid || !right.valid)
            { pose.IsGap = true; return pose; }
            double fraction = (time-left.timeSeconds)/interval;
            SetQuality(pose,left);
            if (Measured(left) && Measured(right))
            {
                pose.MeasuredRadians = new double[RecordedRun.CanonicalJoints.Length];
                for (int i = 0; i < pose.MeasuredRadians.Length; i++)
                    pose.MeasuredRadians[i] = left.measuredRadians[i]+(right.measuredRadians[i]-left.measuredRadians[i])*fraction;
                if (left.measuredGripperPercent.HasValue && right.measuredGripperPercent.HasValue)
                    pose.MeasuredGripperPercent = left.measuredGripperPercent.Value+
                        (right.measuredGripperPercent.Value-left.measuredGripperPercent.Value)*fraction;
                pose.IsInterpolated = true;
            }
            if (Target(left) && Target(right))
            {
                pose.TargetRadians = Copy(left.targetRadians);
                pose.TargetGripperPercent = left.targetGripperPercent;
            }
            pose.IsGap = (HasMeasuredChannel && !pose.MeasuredValid) ||
                (HasTargetChannel && !pose.TargetValid);
            return pose;
        }

        static bool Measured(RecordedSample sample) => sample.valid && sample.measuredValid && sample.measuredRadians != null;
        static void SetQuality(RecordedPose pose,RecordedSample sample)
        {
            pose.GripperTicks=sample.gripperTicks;
            pose.OutsideRangeJoints=sample.outsideRangeJoints == null ? null : (string[])sample.outsideRangeJoints.Clone();
        }
        static bool Target(RecordedSample sample) => sample.valid && sample.targetValid && sample.targetRadians != null;
        static double[] Copy(double[] values) => values == null ? null : (double[])values.Clone();
        static void RequireFinite(double value)
        { if (!RecordedRun.Finite(value)) throw new ArgumentOutOfRangeException(nameof(value), "Time must be finite"); }
    }
}
