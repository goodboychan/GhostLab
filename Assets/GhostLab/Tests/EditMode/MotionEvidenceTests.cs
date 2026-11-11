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
                string path=Path.Combine(project,"Logs","0.6.0-"+name+"-facts.json");
                File.WriteAllText(path,JsonConvert.SerializeObject(new {version=1,source=run.sourceType,facts}));
            }
            Verify(share,2.794788940414215,12.251633612289265,"share");
            Verify(sample,3,17,"judge");
        }
    }
}
