using System;
using System.Collections.Generic;
using System.Globalization;

namespace GhostLab
{
    // Accept only frames already validated by LiveMonitor. GX10 supplies all recorded timestamps.
    public sealed class LiveCapture
    {
        public const double Limit = 20;
        public const double MaxGap = .35;
        readonly List<RecordedSample> samples = new List<RecordedSample>();
        readonly LiveJointFrame first;
        readonly string startUtc;
        readonly double startTime;
        long lastSequence;
        bool interrupted;
        public bool Finished { get; private set; }
        public bool SessionChanged { get; private set; }
        public int Count => samples.Count;
        public double Duration => samples.Count == 0 ? 0 : samples[samples.Count-1].timeSeconds;

        public LiveCapture(LiveJointFrame accepted,double now,DateTime utc)
        {
            first=accepted ?? throw new ArgumentNullException(nameof(accepted));
            startTime=now;
            startUtc=utc.ToUniversalTime().ToString("O",CultureInfo.InvariantCulture);
            Append(accepted);
        }
        public double TimeUsed(double now) => Math.Max(0,Math.Min(Limit,now-startTime));
        public void MarkGap() => interrupted = true;
        public void Append(LiveJointFrame f)
        {
            if (Finished) return;
            if (f.sessionId!=first.sessionId || f.clockDomain!=first.clockDomain)
            { SessionChanged=true; Finished=true; return; }
            double t=f.robotMonotonicSeconds.Value-first.robotMonotonicSeconds.Value;
            if (t>Limit) {Finished=true;return;}
            if (samples.Count!=0 && (t<=Duration || f.sequence.Value<=lastSequence)) return;
            samples.Add(new RecordedSample {
                timeSeconds=t, measuredRadians=(double[])f.qMeasRad.Clone(), measuredGripperPercent=f.gripperPercent,
                gripperTicks=f.gripperTicks, outsideRangeJoints=f.outsideRangeJoints==null?null:(string[])f.outsideRangeJoints.Clone(),
                sourceSequence=f.sequence, targetValid=false,
                breakBefore=samples.Count>0 && (interrupted || f.sequence.Value!=lastSequence+1 || t-Duration>MaxGap)
            });
            interrupted=false; lastSequence=f.sequence.Value;
            if (t>=Limit) Finished=true;
        }
        public RecordedRun Finish()
        {
            Finished=true;
            if (Count<2) return null;
            return new RecordedRun {
                schemaVersion=1, runId="clip-"+Guid.NewGuid().ToString("N"), sourceType="Recorded",
                title="My recording", targetSemantic="NoTargetRecorded", clockDomain=first.clockDomain,
                sourceTimeOriginSeconds=first.robotMonotonicSeconds, captureSession=first.sessionId,
                robotId=first.robotId, capturedUtc=startUtc, mappingId=first.mappingId, robotProfileId=first.profileId,
                modelHash=first.modelHash, calibrationId=first.calibrationId, mappingVerified=false,
                jointNames=(string[])RecordedRun.CanonicalJoints.Clone(), jointUnit="radians", gripperUnit="percent",
                interpolation=RecordedRun.Interpolation, durationSeconds=Duration, maxInterpolationGapSeconds=MaxGap, samples=samples.ToArray()
            };
        }
    }
}
