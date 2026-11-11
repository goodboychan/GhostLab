using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace GhostLab.Tests
{
    public sealed class LiveCaptureTests
    {
        const string SessionId="aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        static LiveJointFrame Frame(long seq,double t) => new LiveJointFrame {
            sessionId=SessionId,clockDomain="gx10.test",robotId="follower",profileId="profile",mappingId="mapping",
            calibrationId="cal",modelHash="hash",sequence=seq,robotMonotonicSeconds=t,
            qMeasRad=new[]{t/100,0,0,0,0},gripperPercent=42
        };
        static RecordedRun Make()
        {
            var c=new LiveCapture(Frame(1,100),0,DateTime.UtcNow);
            c.Append(Frame(2,100.1)); c.Append(Frame(3,100.2)); return c.Finish();
        }
        [Test] public void SavedRangePinsOriginalAcrossTwoSlotRotationsAndKeepsExactCursor()
        {
            string home=Path.Combine(Path.GetTempPath(),"GhostLab-book-"+Guid.NewGuid().ToString("N"));
            try
            {
                var clips=new CaptureStore(home); var reviews=new ReviewStore(home);
                var first=Make(); clips.Save(first);
                var player=new RecordedPlayback(first);
                player.Seek(.025);player.MarkStart();player.Seek(.16);player.MarkEnd();
                player.Seek(.09);player.ToggleSpeed();
                var saved=reviews.Save(player,first,"example","Recheck");
                clips.Save(Make());clips.Save(Make());
                Assert.That(clips.Load(out _).runId,Is.Not.EqualTo(first.runId));
                var fresh=new ReviewStore(home);
                File.WriteAllText(Path.Combine(home,"reviews","review-damaged.json"),"{}");
                var cards=fresh.List(out string warning);
                Assert.That(cards.Count,Is.EqualTo(1)); Assert.That(warning,Is.Not.Empty);
                var restored=new RecordedPlayback(fresh.LoadClip(cards[0].runId));
                cards[0].Restore(restored);
                Assert.That(cards[0].id,Is.EqualTo(saved.id));
                Assert.That(cards[0].tag,Is.EqualTo("Recheck"));
                Assert.That(restored.RangeStart,Is.EqualTo(.025));Assert.That(restored.RangeEnd,Is.EqualTo(.16));
                Assert.That(restored.Elapsed,Is.EqualTo(.09));Assert.That(restored.Speed,Is.EqualTo(.25));
                Assert.That(restored.Playing,Is.False);
                Assert.Throws<InvalidDataException>(()=>fresh.LoadClip("../../outside"));
            }
            finally{if(Directory.Exists(home))Directory.Delete(home,true);}
        }
        [Test] public void ShortClipMomentPinsItsSourceAndSurvivesSlotRotationAndRetries()
        {
            string home=Path.Combine(Path.GetTempPath(),"GhostLab-moment-"+Guid.NewGuid().ToString("N"));
            try
            {
                var clips=new CaptureStore(home);var store=new ReviewStore(home);
                var original=Make();clips.Save(original);var player=new RecordedPlayback(original);
                var facts=MotionEvidence.Extract(player,0,player.Duration);var line=MotionEvidence.Local(facts)[0];
                var moment=new SavedMoment{parentId=Guid.NewGuid().ToString("N"),fact=Array.Find(facts,f=>f.id==line.eventId),
                    line=line,provenance=SavedMoment.OnDevice,evidenceStart=0,evidenceEnd=player.Duration};
                player.PlayMoment(moment.fact.time);
                Assert.Throws<InvalidDataException>(()=>store.Save(player,original,"example","Recheck",moment));
                player.Tick(10);var card=store.Save(player,original,"example","Recheck",moment);
                Assert.That(card.start,Is.Zero);Assert.That(card.end,Is.EqualTo(player.Duration));
                Assert.That(card.cursor,Is.EqualTo(moment.fact.time));Assert.That(card.speed,Is.EqualTo(.25));
                Assert.That(store.Save(player,original,"example","Recheck",moment).id,Is.EqualTo(card.id));
                moment.fact.kind="unsupported";
                Assert.Throws<InvalidDataException>(()=>store.Save(player,original,"example","Recheck",moment));
                clips.Save(Make());clips.Save(Make());
                var fresh=new ReviewStore(home);var saved=fresh.List(out _).Single();
                var restored=new RecordedPlayback(fresh.LoadClip(saved.runId));saved.Restore(restored);
                Assert.That(restored.Elapsed,Is.EqualTo(card.cursor));Assert.That(saved.moment.provenance,Is.EqualTo(SavedMoment.OnDevice));
            }
            finally{if(Directory.Exists(home))Directory.Delete(home,true);}
        }
        [Test] public void MissingSourceCannotPublishADanglingReview()
        {
            string home=Path.Combine(Path.GetTempPath(),"GhostLab-book-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new ReviewStore(home);var run=Make();var player=new RecordedPlayback(run);
                player.Seek(.1);player.MarkEnd();
                Assert.Throws<InvalidDataException>(()=>store.Save(player,null,"example","Share"));
                Assert.That(store.List(out _),Is.Empty);
            }
            finally{if(Directory.Exists(home))Directory.Delete(home,true);}
        }
        [Test] public void CapturesSourceTimeQualityAndNeverBridgesMissingSamples()
        {
            var c=new LiveCapture(Frame(5,100),13,DateTime.UtcNow);
            var f=Frame(6,100.1); f.outsideRangeJoints=new[]{"gripper"}; f.gripperTicks=2018; f.gripperPercent=null;
            c.Append(f); c.Append(f); f.qMeasRad[0]=99;
            c.MarkGap(); c.Append(Frame(7,100.19)); c.Append(Frame(9,100.3));
            var run=c.Finish(); Assert.That(CaptureStore.IsCapture(run),Is.True);
            var player=new RecordedPlayback(run);
            Assert.That(player.HasTargetChannel,Is.False);
            Assert.That(player.Count,Is.EqualTo(4));
            var exact=player.EvaluateAt(player.SampleTime(1));
            Assert.That(exact.GripperTicks,Is.EqualTo(2018));
            Assert.That(exact.MeasuredGripperPercent,Is.Null);
            Assert.That(exact.MeasuredRadians[0],Is.EqualTo(1.001).Within(.00001));
            Assert.That(player.EvaluateAt(.15).IsGap,Is.True);
            Assert.That(player.EvaluateAt(.25).IsGap,Is.True);
            Assert.That(player.StartsNewSpan(2) && player.StartsNewSpan(3),Is.True);
        }
        [Test] public void ANewSessionOrTimeLimitCannotExtendACapture()
        {
            var c=new LiveCapture(Frame(4,10),0,DateTime.UtcNow);
            c.Append(Frame(5,29.9)); c.Append(Frame(6,30.1)); Assert.That(c.Finished,Is.True);
            Assert.That(c.Finish().durationSeconds,Is.EqualTo(19.9).Within(.00001));
            c=new LiveCapture(Frame(1,100),0,DateTime.UtcNow);
            var next=Frame(1,4); next.sessionId="bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
            c.Append(next); Assert.That(c.Finished,Is.True); Assert.That(c.Finish(),Is.Null);
        }
        [Test] public void SelectedIntervalAndQuarterSpeedUseOnePlaybackClock()
        {
            var p=new RecordedPlayback(Make());
            p.Seek(.05); Assert.That(p.MarkStart(),Is.True);
            p.Seek(.15); Assert.That(p.MarkEnd(),Is.True);
            p.Seek(0); p.ToggleSpeed(); p.Play(); p.Tick(.2);
            Assert.That(p.Elapsed,Is.EqualTo(.1).Within(1e-8));
            p.Tick(1); Assert.That(p.Playing,Is.False); Assert.That(p.Elapsed,Is.EqualTo(.15));
            p.Play(); Assert.That(p.Elapsed,Is.EqualTo(.05)); p.ClearRange(); p.Restart();
            Assert.That(p.Elapsed,Is.Zero); Assert.That(p.HasRange,Is.False);
        }
        [Test] public void DamagedReplacementOrInvalidCaptureKeepsThePreviousClip()
        {
            string folder=Path.Combine(Path.GetTempPath(),"GhostLab-clip-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new CaptureStore(folder); var a=Make(); var b=Make();
                store.Save(a);store.Save(b);
                Assert.That(new CaptureStore(folder).Load(out _).runId,Is.EqualTo(b.runId));
                var path=Directory.GetFiles(folder,"motion-clip-*.json").Single(f=>File.ReadAllText(f).Contains(b.runId));
                File.WriteAllText(path,"{broken");
                Assert.That(store.Load(out string note).runId,Is.EqualTo(a.runId));
                Assert.That(note,Is.Not.Empty);
                b.samples[0].targetValid=true;
                Assert.Throws<InvalidDataException>(()=>store.Save(b));
                Assert.That(store.Load(out _).runId,Is.EqualTo(a.runId));
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }
        }
    }
}
