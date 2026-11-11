using NUnit.Framework;

namespace GhostLab.Tests
{
    public sealed class LiveMonitorTests
    {
        const string SessionA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", SessionB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        LiveMonitor monitor;
        [SetUp] public void Start()
        {
            monitor = new LiveMonitor("robot","model","geometry","mapping","calibration",.75);
            monitor.Begin("observer");
        }
        static LiveJointFrame Frame(long poll, long sequence, string session = SessionA) => new LiveJointFrame {
            protocolVersion=1, observerId="observer", poll=poll, kind="measured", valid=true, robotId="robot",
            sessionId=session, sequence=sequence, clockDomain="source clock", readStartMonotonicSeconds=sequence-.01,
            robotMonotonicSeconds=sequence, ageSeconds=.02, profileId="model", modelHash="geometry", mappingId="mapping",
            calibrationId="calibration", jointSchema=LiveMonitor.JointSchema, mappingVerified=false,
            qMeasRad=new double[] {sequence / 100.0,0,0,0,0}, gripperPercent=50
        };
        bool Receive(LiveJointFrame frame) => monitor.Receive(frame,frame.poll.Value,10,.03,10);

        [Test] public void DuplicatesAndOutOfOrderFramesDoNotRefreshOrReplaceThePose()
        {
            Assert.That(Receive(Frame(1,3)),Is.True);
            Assert.That(Receive(Frame(2,3)),Is.False);
            Assert.That(Receive(Frame(3,2)),Is.False);
            Assert.That(monitor.Status(10.8),Is.EqualTo(LiveStatus.Stale));
            Assert.That(monitor.Measured[0],Is.EqualTo(.03));
            Assert.That(Receive(Frame(4,6)),Is.True);
            Assert.That(monitor.SkippedSequences,Is.EqualTo(2));
        }
        [Test] public void ClientPauseAndOldSourceSamplesFreezeLastPose()
        {
            Receive(Frame(1,1));
            Assert.That(monitor.Receive(Frame(2,2),2,10,.01,11),Is.False);
            Assert.That(monitor.Measured[0],Is.EqualTo(.01));
            var old = Frame(3,3); old.ageSeconds=.8;
            Assert.That(Receive(old),Is.False);
            Assert.That(monitor.Status(10),Is.EqualTo(LiveStatus.Stale));
        }
        [Test] public void NewSessionRestartsSequenceAndRetiredSessionCannotReturn()
        {
            Receive(Frame(1,300)); Assert.That(Receive(Frame(2,1,SessionB)),Is.True);
            Assert.That(Receive(Frame(3,301)),Is.False);
            Assert.That(monitor.SessionId,Is.EqualTo(SessionB));
            monitor.Disconnect(); Assert.That(Receive(Frame(4,2,SessionB)),Is.False);
            Assert.That(monitor.Status(10),Is.EqualTo(LiveStatus.Disconnected));
        }
        [Test] public void WrongModelClockObserverOrMissingChannelCannotLookLive()
        {
            var frame = Frame(1,1); frame.mappingId="other";
            Assert.That(Receive(frame),Is.False);
            Assert.That(monitor.Status(10),Is.EqualTo(LiveStatus.ProfileMismatch));
            frame=Frame(2,1); frame.observerId="old";
            Assert.That(Receive(frame),Is.False);
            frame=Frame(3,1); frame.qMeasRad[1]=double.NaN;
            Assert.That(Receive(frame),Is.False);
            Assert.That(monitor.Measured,Is.Null);
            Receive(Frame(4,1)); frame=Frame(5,2); frame.clockDomain="other";
            Assert.That(Receive(frame),Is.False);
        }
        [Test] public void OutOfRangeFeedbackUpdatesThePoseAndExpiresLikeNormalFeedback()
        {
            var f = Frame(1,1); f.kind="measured_outside_range"; f.outsideRangeJoints=new[]{"elbow_flex"};
            f.qMeasRad[2]=-1.49;
            Assert.That(Receive(f),Is.True);
            Assert.That(monitor.Status(10),Is.EqualTo(LiveStatus.OutsideRange));
            Assert.That(monitor.RangeLabel,Is.EqualTo("Elbow"));
            Assert.That(monitor.Measured[2],Is.EqualTo(-1.49));
            Assert.That(monitor.Status(11),Is.EqualTo(LiveStatus.Stale));
            Assert.That(Receive(Frame(2,2)),Is.True);
            Assert.That(monitor.Status(10),Is.EqualTo(LiveStatus.Live));
            Assert.That(monitor.RangeLabel,Is.Empty);
            Assert.That(monitor.ChannelLabel(2),Is.EqualTo("Elbow"));
        }
        [Test] public void UnknownChannelsOrClippedGripperValuesCannotMasqueradeAsMeasured()
        {
            var f=Frame(1,1); f.kind="measured_outside_range"; f.outsideRangeJoints=new[]{"other"};
            Assert.That(Receive(f),Is.False);
            f=Frame(2,2); f.kind="measured_outside_range"; f.outsideRangeJoints=new[]{"gripper"};
            f.gripperPercent=0; f.gripperTicks=2018;
            Assert.That(Receive(f),Is.False);
            f.poll=3; f.gripperPercent=null;
            Assert.That(Receive(f),Is.True);
            Assert.That(monitor.GripperPercent,Is.Null);
            Assert.That(monitor.GripperTicks,Is.EqualTo(2018));
            f.poll=4; f.sequence=3; f.outsideRangeJoints=new[]{"gripper","gripper"};
            Assert.That(Receive(f),Is.False);
        }
        [Test] public void LiveSessionCannotRestoreNetworkAccessOrChangeDemoArmDraft()
        {
            var session = new Session(); double height=session.Draft.height;
            session.SelectRecordedRun("origin"); session.SetRecordedPlaybackPosition(7.5);
            session.ObserveLive(); Assert.That(session.IsLive,Is.True);
            Assert.That(session.BeginDrag(),Is.False);
            var restored = new Session(SaveStore.Decode(SaveStore.Encode(session.Snapshot)));
            Assert.That(restored.IsRecorded,Is.True); Assert.That(restored.IsLive,Is.False);
            Assert.That(restored.Snapshot.recordedPlaybackSeconds,Is.EqualTo(7.5));
            Assert.That(restored.Draft.height,Is.EqualTo(height));
        }
    }
}
