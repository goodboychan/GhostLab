using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace GhostLab.Tests
{
    public sealed class MotionEvidenceTests
    {
        static RecordedRun Fixture()=>new RecordedRun{schemaVersion=1,sourceType="Recorded",runId="test",title="Fixture",robotProfileId="p",
            mappingId="m",targetSemantic="none",clockDomain="local",jointUnit="radians",gripperUnit="percent",
            interpolation=RecordedRun.Interpolation,jointNames=RecordedRun.CanonicalJoints,maxInterpolationGapSeconds=.3,durationSeconds=1.2,
            samples=new[]{Sample(0,0),Sample(.2,-.8),Sample(1,.8),Sample(1.2,.9)}};
        static RecordedSample Sample(double t,double pan)=>new RecordedSample{timeSeconds=t,measuredRadians=new[]{pan,0d,0d,0d,0d},measuredGripperPercent=30};
        [Test] public void GapsNeverBecomeAnAnchorOrAFalseReversal()
        {
            var player=new RecordedPlayback(Fixture());
            Assert.That(MotionEvidence.Extract(player,.3,.8),Is.Empty);
            var facts=MotionEvidence.Extract(player,0,1.2);
            Assert.That(Array.Exists(facts,f=>f.kind.StartsWith("turn")),Is.False);
            Assert.That(Array.TrueForAll(facts,f=>player.EvaluateAt(f.time).MeasuredValid),Is.True);
            var shortRange=MotionEvidence.Extract(player,.05,.08);
            Assert.That(shortRange.Length,Is.GreaterThan(0));
            Assert.That(Array.TrueForAll(shortRange,f=>f.time>=.05&&f.time<=.08),Is.True);
        }
        [Test] public void OnlySupportedUniqueAnchorIdsCanBecomeButtons()
        {
            var facts=MotionEvidence.Extract(new RecordedPlayback(Fixture()),0,.2);
            var lines=MotionEvidence.Local(facts);
            Assert.That(MotionEvidence.ValidLines(facts,lines),Is.True);
            Assert.That(MotionEvidence.ValidLines(facts,new[]{lines[0],lines[0]}),Is.False);
            Assert.That(MotionEvidence.ValidLines(facts,new[]{new MotionLine{eventId="e999",sentence="Invalid."}}),Is.False);
        }
        [Test] public void ContextReplayUsesQuarterSpeedAndStopsWithinTheSavedWindow()
        {
            var p=new RecordedPlayback(Fixture());p.Seek(.1);p.MarkStart();p.Seek(1.1);p.MarkEnd();
            Assert.That(p.PlayMoment(1.2),Is.False);
            Assert.That(p.PlayMoment(.11),Is.True);Assert.That(p.Elapsed,Is.EqualTo(.1));
            Assert.That(p.DisplaySpeed,Is.EqualTo(.25));Assert.That(p.Speed,Is.EqualTo(1));
            p.Tick(20);Assert.That(p.Elapsed,Is.EqualTo(1.1));Assert.That(p.Playing,Is.False);
            Assert.That(p.RangeStart,Is.EqualTo(.1));Assert.That(p.RangeEnd,Is.EqualTo(1.1));
            p.PlayMoment(.5);p.SetSuspended(true);p.SetSuspended(false);Assert.That(p.Playing,Is.False);
        }
        [TestCase(12.0,"turn_high")]
        [TestCase(5.0,"peak")]
        [TestCase(-12.0,"turn_low")]
        [TestCase(-5.0,"trough")]
        public void TwoSidedExcursionDeterminesTheVerb(double degrees,string expected)
        {
            var run=Fixture();run.durationSeconds=.4;
            run.samples=new[]{Sample(0,0),Sample(.2,degrees*Math.PI/180),Sample(.4,0)};
            var fact=Array.Find(MotionEvidence.Extract(new RecordedPlayback(run),0,.4),f=>f.joint=="base");
            Assert.That(fact.kind,Is.EqualTo(expected));Assert.That(fact.time,Is.EqualTo(.2));
            Assert.That(MotionEvidence.CardBody(fact,"Base rotation turned high."),Is.EqualTo(MotionEvidence.Description(fact)));
            Assert.That(MotionEvidence.Description(fact).Contains("direction"),Is.EqualTo(expected.StartsWith("turn")));
        }
        [Test] public void LegacyMetaCardRetainsItsSourceAnchorsAndReadableValues()
        {
            string file=Path.Combine(Application.dataPath,"../docs/evidence/Quest2-0.6.0-saved-note.json");
            var saved=JObject.Parse(File.ReadAllText(file));var facts=saved["facts"].ToObject<MotionFact[]>();
            var lines=saved["reply"]["lines"].ToObject<MotionLine[]>();
            Assert.That(MotionEvidence.CardBody(facts[0],lines[0].sentence),Is.EqualTo("Reverses direction at 40.5°."));
            Assert.That(MotionEvidence.CardBody(facts[3],lines[1].sentence),Is.EqualTo("Reverses direction at −21.8°."));
            Assert.That(facts[0].time,Is.EqualTo(6.7417));Assert.That(facts[3].time,Is.EqualTo(12.1417));
            var run=JsonConvert.DeserializeObject<RecordedRun>(Resources.Load<TextAsset>("SO101/run").text);
            var player=new RecordedPlayback(run);var current=MotionEvidence.Extract(player,3,12.6084);
            Assert.That(MotionEvidence.SupportsStoredFacts(player,3,12.6084,facts,current));
            facts[0].kind="trough";
            Assert.That(MotionEvidence.SupportsStoredFacts(player,3,12.6084,facts,current),Is.False);
        }
        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void InteriorReversalsRemainVisibleWhenTheLargestExcursionEndsTheRange(double sign)
        {
            var run=Fixture();run.durationSeconds=.6;
            run.samples=new[]{Sample(0,0),Sample(.2,sign*30*Math.PI/180),
                Sample(.4,sign*15*Math.PI/180),Sample(.6,sign*40*Math.PI/180)};
            var fact=Array.Find(MotionEvidence.Extract(new RecordedPlayback(run),0,.6),f=>f.joint=="base");
            Assert.That(fact.kind,Is.EqualTo(sign>0?"turn_high":"turn_low"));
            Assert.That(fact.time,Is.EqualTo(.2));
            Assert.That(fact.from,Is.EqualTo(0));Assert.That(fact.to,Is.EqualTo(sign*15));
        }
        [TestCase(12,7,"peak")]
        [TestCase(-12,-7,"trough")]
        [TestCase(8,0,"turn_high")]
        [TestCase(-8,0,"turn_low")]
        [TestCase(8,.00001,"peak")]
        [TestCase(-8,-.00001,"trough")]
        public void TheSmallerSideOfAnAsymmetricTurnControlsTheThreshold(double peak,double end,string kind)
        {
            var run=Fixture();run.durationSeconds=.4;
            run.samples=new[]{Sample(0,0),Sample(.2,peak*Math.PI/180),Sample(.4,end*Math.PI/180)};
            var fact=Array.Find(MotionEvidence.Extract(new RecordedPlayback(run),0,.4),f=>f.joint=="base");
            Assert.That(fact.kind,Is.EqualTo(kind));
        }
        [Test] public void AFlatPeakUsesItsFirstSampleAndSmallRipplesDoNotHideTheMainTurn()
        {
            var run=Fixture();run.durationSeconds=.8;
            run.samples=new[]{Sample(0,0),Sample(.2,12*Math.PI/180),Sample(.4,12*Math.PI/180),
                Sample(.6,12*Math.PI/180),Sample(.8,0)};
            var fact=Array.Find(MotionEvidence.Extract(new RecordedPlayback(run),0,.8),f=>f.joint=="base");
            Assert.That(fact.time,Is.EqualTo(.2));Assert.That(fact.kind,Is.EqualTo("turn_high"));
            run.samples[2]=Sample(.4,11.8*Math.PI/180);run.samples[3]=Sample(.6,12.2*Math.PI/180);
            fact=Array.Find(MotionEvidence.Extract(new RecordedPlayback(run),0,.8),f=>f.joint=="base");
            Assert.That(fact.time,Is.EqualTo(.6));Assert.That(fact.kind,Is.EqualTo("turn_high"));
        }
        [Test] public void CrossesOnceOnSourceClockAndKeepsNaturalFinishSeparateFromInterruptions()
        {
            var run=JsonConvert.DeserializeObject<RecordedRun>(Resources.Load<TextAsset>("SO101/run").text);
            var p=new RecordedPlayback(run);p.Seek(3);p.MarkStart();p.Seek(12.6084);p.MarkEnd();
            const double t=6.7417;
            Assert.That(p.SelectMoment(t));Assert.That(p.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.Selected));
            p.PlayMoment(t);p.Tick(3.1);Assert.That(p.CrossedMoment,Is.False);
            Assert.That(p.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.Replaying));
            p.Tick(.11);Assert.That(p.CrossedMoment);p.Tick(12);
            Assert.That(p.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.Finished));Assert.That(p.Elapsed,Is.EqualTo(7.9417).Within(1e-8));
            p.PlayMoment(t);Assert.That(p.CrossedMoment,Is.False);p.Pause();Assert.That(p.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.None));
            p.PlayMoment(p.RangeStart);Assert.That(p.CrossedMoment);p.Seek(t);Assert.That(p.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.None));
            p.PlayMoment(p.RangeEnd);p.Tick(20);Assert.That(p.CrossedMoment);Assert.That(p.Elapsed,Is.EqualTo(p.RangeEnd));
            p.Play();Assert.That(p.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.None));
        }
        [Test] public void RealRecordingAndBundledJudgeSelectionExportTheEvidenceUsedByTheApp()
        {
            var project=Directory.GetParent(Application.dataPath).FullName;
            var share=JObject.Parse(File.ReadAllText(Path.Combine(project,"docs/evidence/Quest2-0.3.0-captured-clip.json")))["clip"].ToObject<RecordedRun>();
            var sample=JsonConvert.DeserializeObject<RecordedRun>(Resources.Load<TextAsset>("SO101/run").text);
            void Verify(RecordedRun run,double start,double end,string name)
            {
                var player=new RecordedPlayback(run);var facts=MotionEvidence.Extract(player,start,end);
                Assert.That(facts.Length,Is.GreaterThan(1));
                Assert.That(Array.TrueForAll(facts,f=>f.time>=start&&f.time<=end&&player.EvaluateAt(f.time).MeasuredValid));
                if(name=="share")Assert.That(Array.Exists(facts,f=>f.joint=="base"&& f.kind=="turn_low" && Math.Abs(f.time-6.42)<.08));
                string path=Path.Combine(project,"Logs",Application.version+"-"+name+"-facts.json");
                File.WriteAllText(path,JsonConvert.SerializeObject(new {version=1,source=run.sourceType,facts}));
            }
            Verify(share,2.794788940414215,12.251633612289265,"share");
            Verify(sample,3,17,"judge");
        }
    }
}
