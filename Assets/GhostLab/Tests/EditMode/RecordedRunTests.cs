using System;
using NUnit.Framework;

namespace GhostLab.Tests
{
    public sealed class RecordedRunTests
    {
        static double[] Angles(double value) => new[] { value, value+1, value+2, value+3, value+4 };
        static RecordedRun Run() => new RecordedRun {
            schemaVersion = 1, runId = "fixture-run", sourceType = "Synthetic", title = "Synthetic test",
            robotProfileId = "so101-fixture", mappingId = "mapping-unverified", mappingVerified = false,
            targetSemantic = "RecordedTargetUnverified", clockDomain = "fixture-relative",
            jointUnit = "radians", gripperUnit = "percent", interpolation = RecordedRun.Interpolation,
            jointNames = (string[])RecordedRun.CanonicalJoints.Clone(), sourceTimeOriginSeconds = 123,
            durationSeconds = .2, maxInterpolationGapSeconds = .15,
            samples = new[] {
                new RecordedSample { timeSeconds = 0, measuredRadians = Angles(0), targetRadians = Angles(10), measuredGripperPercent = 20, targetGripperPercent = 30 },
                new RecordedSample { timeSeconds = .1, measuredRadians = Angles(1), targetRadians = Angles(11), measuredGripperPercent = 40, targetGripperPercent = 50 },
                new RecordedSample { timeSeconds = .2, measuredRadians = Angles(2), targetRadians = Angles(12), measuredGripperPercent = 60, targetGripperPercent = 70 }
            }
        };

        [Test]
        public void MeasuredInterpolationAndHeldTargetKeepDifferentMeanings()
        {
            var playback = new RecordedPlayback(Run());
            RecordedPose pose = playback.EvaluateAt(.05);
            Assert.That(pose.MeasuredRadians[0], Is.EqualTo(.5).Within(1e-12));
            Assert.That(pose.TargetRadians[0], Is.EqualTo(10));
            Assert.That(pose.MeasuredGripperPercent, Is.EqualTo(30));
            Assert.That(pose.TargetGripperPercent, Is.EqualTo(30));
            Assert.That(pose.SourceTimeSeconds, Is.EqualTo(123.05).Within(1e-12));
            Assert.That(pose.IsInterpolated, Is.True);
            Assert.That(playback.MappingVerified, Is.False);
            Assert.That(playback.TargetSemantic, Is.EqualTo("RecordedTargetUnverified"));
        }

        [Test]
        public void SeekEvaluatesExactSamplesWithoutPriorPlaybackOrEvents()
        {
            var playback = new RecordedPlayback(Run());
            playback.Play(); playback.Tick(.17); playback.Seek(.1);
            Assert.That(playback.Playing, Is.False);
            Assert.That(playback.Current.MeasuredRadians[0], Is.EqualTo(1));
            Assert.That(playback.Current.TargetRadians[0], Is.EqualTo(11));
            Assert.That(playback.Current.IsInterpolated, Is.False);
            playback.Seek(0); playback.Seek(.1);
            Assert.That(playback.Current.MeasuredGripperPercent, Is.EqualTo(40));
            playback.Restart();
            Assert.That(playback.Elapsed, Is.Zero);
            Assert.That(playback.Playing, Is.False);
        }
        [TestCase(5e-9)]
        [TestCase(-5e-9)]
        public void AcceptedDurationRoundingEndsOnTheFinalSample(double error)
        {
            var run=Run();run.durationSeconds+=error;
            Assert.That(run.IsValid(out _),Is.True);
            var playback=new RecordedPlayback(run);
            Assert.That(playback.Duration,Is.EqualTo(.2));
            playback.Play();playback.Tick(10);
            Assert.That(playback.Current.LowerSampleIndex,Is.EqualTo(2));
            Assert.That(playback.Current.UpperSampleIndex,Is.EqualTo(2));
            Assert.That(playback.EvaluateAt(1).MeasuredRadians[0],Is.EqualTo(2));
            Assert.That(run.durationSeconds,Is.EqualTo(.2+error),"Import metadata remains unchanged");
        }

        [Test]
        public void LongOrMissingIntervalsNeverBecomeMeasuredMotion()
        {
            RecordedRun run = Run(); run.samples[2].timeSeconds = run.durationSeconds = 1;
            var playback = new RecordedPlayback(run);
            RecordedPose gap = playback.EvaluateAt(.5);
            Assert.That(gap.IsGap, Is.True);
            Assert.That(gap.MeasuredRadians, Is.Null);
            Assert.That(gap.TargetRadians, Is.Null);
            Assert.That(playback.EvaluateAt(1).MeasuredValid, Is.True);
            run = Run(); run.samples[1].valid = false;
            playback = new RecordedPlayback(run);
            Assert.That(playback.EvaluateAt(.05).IsGap, Is.True);
            Assert.That(playback.EvaluateAt(.1).MeasuredValid, Is.False);
            Assert.That(playback.EvaluateAt(.15).TargetValid, Is.False);
        }

        [Test]
        public void MissingTargetIsNotCopiedFromMeasuredAndChannelsFailIndependently()
        {
            RecordedRun run = Run();
            foreach (RecordedSample sample in run.samples)
            { sample.targetRadians = null; sample.targetGripperPercent = null; }
            var playback = new RecordedPlayback(run);
            Assert.That(playback.HasTargetChannel, Is.False);
            Assert.That(playback.EvaluateAt(.05).TargetRadians, Is.Null);
            Assert.That(playback.EvaluateAt(.05).IsGap, Is.False);
            run = Run(); run.samples[1].measuredValid = false;
            RecordedPose pose = new RecordedPlayback(run).EvaluateAt(.1);
            Assert.That(pose.MeasuredRadians, Is.Null);
            Assert.That(pose.TargetRadians[0], Is.EqualTo(11));
            Assert.That(pose.IsGap, Is.True);
        }

        [Test]
        public void PauseSuspendAndResumeNeverAutoplay()
        {
            var playback = new RecordedPlayback(Run());
            playback.Play(); playback.Tick(.03); playback.SetSuspended(true); playback.Tick(1);
            Assert.That(playback.Elapsed, Is.EqualTo(.03));
            Assert.That(playback.Play(), Is.False);
            playback.SetSuspended(false); playback.Tick(1);
            Assert.That(playback.Playing, Is.False);
            Assert.That(playback.Elapsed, Is.EqualTo(.03));
            Assert.That(playback.Play(), Is.True); playback.Tick(1);
            Assert.That(playback.Elapsed, Is.EqualTo(playback.Duration));
            Assert.That(playback.Playing, Is.False);
        }

        [Test]
        public void EndpointsClampWithActualSampleTimeWithoutExtrapolating()
        {
            var playback = new RecordedPlayback(Run());
            RecordedPose before = playback.EvaluateAt(-1), after = playback.EvaluateAt(1);
            Assert.That(before.TimeSeconds, Is.Zero);
            Assert.That(after.TimeSeconds, Is.EqualTo(.2));
            Assert.That(after.MeasuredRadians[0], Is.EqualTo(2));
            Assert.That(after.SourceTimeSeconds, Is.EqualTo(123.2).Within(1e-12));
            Assert.That(before.IsClamped && after.IsClamped, Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Seek(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.Tick(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => playback.EvaluateAt(double.PositiveInfinity));
        }

        [Test]
        public void EditingSourceOrReturnedArraysCannotChangeAnExistingPlayback()
        {
            RecordedRun run = Run(); var playback = new RecordedPlayback(run);
            run.samples[0].measuredRadians[0] = 100; run.samples[1].timeSeconds = 10;
            playback.EvaluateAt(.05).MeasuredRadians[0] = 200;
            Assert.That(playback.EvaluateAt(.05).MeasuredRadians[0], Is.EqualTo(.5).Within(1e-12));
        }

        [Test]
        public void MalformedTimesUnitsChannelsAndUnknownSchemasAreRejected()
        {
            Action<RecordedRun>[] mutations = {
                run => run.schemaVersion = 2,
                run => run.jointUnit = "degrees",
                run => run.jointNames[0] = "gripper",
                run => run.samples[0].timeSeconds = .01,
                run => run.samples[1].timeSeconds = 0,
                run => run.samples[1].timeSeconds = double.NaN,
                run => run.samples[1].measuredRadians = new double[6],
                run => run.samples[1].targetRadians[1] = double.PositiveInfinity,
                run => run.samples[1].measuredGripperPercent = double.NaN,
                run => run.maxInterpolationGapSeconds = 0,
                run => run.durationSeconds = .3,
                run => run.clockDomain = ""
            };
            foreach (Action<RecordedRun> mutate in mutations)
            {
                RecordedRun run = Run(); mutate(run);
                Assert.That(run.IsValid(out _), Is.False);
                Assert.Throws<ArgumentException>(() => new RecordedPlayback(run));
            }
        }
    }
}
