using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace GhostLab.Tests
{
    public sealed class DomainTests
    {
        static CompiledTrajectory Plan(double height = .24, int preset = 0, long revision = 0) =>
            new CompiledTrajectory(new RobotDefinition(),TaskDefinition.Preset(preset),height,revision);
        static void Check(Session session) => session.AcceptValidation(session.Plan,new TrajectoryValidator(session.Plan).Run());
        static void Edit(Session session, double height)
        { Assert.That(session.BeginDrag(),Is.True); session.Move(height); session.Release(); Check(session); }

        [TestCase(0,.10,CheckResult.Blocked)]
        [TestCase(1,.10,CheckResult.Blocked)]
        [TestCase(0,.24,CheckResult.Pass)]
        [TestCase(1,.28,CheckResult.Pass)]
        [TestCase(0,.57,CheckResult.Unreachable)]
        public void ContentHasFailurePassAndUnreachable(int preset, double height, CheckResult expected)
        { Assert.That(new TrajectoryValidator(Plan(height,preset)).Run().Result,Is.EqualTo(expected)); }
        [Test]
        public void EvaluatorIsOrderIndependentAndUsesCartesianSegments()
        {
            var plan = Plan(); Pose later = plan.EvaluateAt(5.7);
            plan.EvaluateAt(8); plan.EvaluateAt(.1);
            Pose again = plan.EvaluateAt(5.7);
            Assert.That(again.Q1,Is.EqualTo(later.Q1));
            for (int i = 0; i <= 210; i++)
            {
                double time = i*.05;
                Pose pose = plan.EvaluateAt(time);
                Assert.That((pose.Tcp-plan.CartesianAt(time,out _)).Length,Is.LessThan(1e-9));
            }
        }
        [Test]
        public void MiddleOfTransferCollisionIsDetected()
        {
            var plan = Plan(.10);
            Assert.That(plan.EvaluateAt(4).Result,Is.EqualTo(CheckResult.Pass));
            Assert.That(plan.EvaluateAt(6.5).Result,Is.EqualTo(CheckResult.Pass));
            var result = new TrajectoryValidator(plan).Run();
            Assert.That(result.Result,Is.EqualTo(CheckResult.Blocked));
            Assert.That(result.FirstIssueTime,Is.InRange(4.01,6.49));
        }
        [Test]
        public void InitialIssueStopsAndAllowsImmediateHandleEditing()
        {
            var session=new Session(); Check(session);
            Assert.That(session.Preview(true),Is.True);
            session.Tick(20);
            Assert.That(session.Draft.workState,Is.EqualTo(WorkState.Editing));
            Assert.That(session.BeginDrag(),Is.True);
            Assert.That(session.IssueReplay,Is.False);
            Assert.That(session.Draft.elapsed,Is.Zero);
        }
        [Test]
        public void BudgetExhaustionAndJointLimitsCannotPass()
        {
            Assert.That(new TrajectoryValidator(Plan(),budget:1).Run().Result,Is.EqualTo(CheckResult.Unknown));
            Assert.That(Plan().Solve(new Point(.012,.10)).Result,Is.Not.EqualTo(CheckResult.Pass));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void EditingAfterIssueReplayReleasesPreviewLock(bool reset)
        {
            var session=new Session(); Check(session);
            Edit(session,.24); Edit(session,.10);
            Assert.That(session.Preview(true),Is.True); session.Tick(20);
            Assert.That(session.IssueReplay,Is.True);
            if(reset) session.Reset(); else session.Undo();
            Check(session);
            Assert.That(session.IssueReplay,Is.False);
            Assert.That(session.Draft.planFingerprint,Is.Null);
            Assert.That(session.Draft.elapsed,Is.Zero);
            Assert.That(session.Validation.Result,Is.EqualTo(reset ? CheckResult.Blocked : CheckResult.Pass));
            Assert.That(session.Preview(reset),Is.True);
        }
        [Test]
        public void FingerprintCoversGeometryTaskAndEdits()
        {
            Assert.That(Plan(.24).Fingerprint,Is.Not.EqualTo(Plan(.25).Fingerprint));
            Assert.That(Plan(.24,0).Fingerprint,Is.Not.EqualTo(Plan(.24,1).Fingerprint));
            var other = new CompiledTrajectory(new RobotDefinition(.30,.28),TaskDefinition.Preset(0),.24,0);
            Assert.That(Plan().Fingerprint,Is.Not.EqualTo(other.Fingerprint));
            Assert.That(Plan(.24,0,0).Fingerprint,Is.EqualTo(Plan(.24,0,5).Fingerprint));
        }
        [Test]
        public void StaleReportCannotReplaceNewerEdit()
        {
            var session = new Session(); var oldPlan = session.Plan;
            var report = new TrajectoryValidator(oldPlan).Run();
            session.BeginDrag(); session.Move(.24);
            Assert.That(session.AcceptValidation(oldPlan,report),Is.False);
            Assert.That(session.Validation,Is.Null);
        }
        [Test]
        public void DragUndoAndResetAreSingleReversibleCommands()
        {
            var session = new Session(); Check(session);
            session.BeginDrag(); session.Move(.18); session.Move(.21); session.Move(.24); session.Release(); Check(session);
            Assert.That(session.Draft.undo.Count,Is.EqualTo(1));
            session.Reset(); Check(session); session.Undo(); Check(session);
            Assert.That(session.Draft.height,Is.EqualTo(.24));
            session.Undo(); Assert.That(session.Draft.height,Is.EqualTo(.10));
        }
        [Test]
        public void LostDragRetainsCandidateWithoutCommitting()
        {
            var session = new Session(); Check(session);
            session.BeginDrag(); session.Move(.24); session.CancelSelection(); Check(session);
            Assert.That(session.Draft.recoveredDraft,Is.True);
            Assert.That(session.Draft.committedHeight,Is.EqualTo(.10));
            Assert.That(session.Draft.undo.Count,Is.Zero);
            session.BeginDrag(); session.Move(.26); session.Release(); Check(session);
            Assert.That(session.Draft.undo.Count,Is.EqualTo(1));
            session.Undo(); Assert.That(session.Draft.height,Is.EqualTo(.10));
        }
        [Test]
        public void UndoBeforeRegrabAndResetPreserveRecoveredSemantics()
        {
            var session = new Session(); Check(session);
            session.BeginDrag(); session.Move(.24); session.CancelSelection(); Check(session);
            session.Reset(); Check(session); session.Undo(); Check(session);
            Assert.That(session.Draft.recoveredDraft,Is.True);
            Assert.That(session.Draft.committedHeight,Is.EqualTo(.10));
            session.Undo(); Assert.That(session.Draft.height,Is.EqualTo(.10));
        }
        [Test]
        public void PassingRecoveredPreviewAcceptsExactlyOneCommand()
        {
            var session = new Session(); Check(session);
            session.BeginDrag(); session.Move(.24); session.CancelSelection(); Check(session);
            Assert.That(session.Preview(),Is.True);
            Assert.That(session.Draft.undo.Count,Is.EqualTo(1));
            Assert.That(session.Draft.recoveredDraft,Is.False);
        }
        [Test]
        public void TrackingRequiresNeutralThenFreshPinch()
        {
            var gate = new GripGate();
            gate.Sample(true,false,.13);
            Assert.That(gate.Sample(true,true,.01),Is.EqualTo(GripGate.Edge.Press));
            Assert.That(gate.Sample(false,false,.01),Is.EqualTo(GripGate.Edge.Cancel));
            Assert.That(gate.Sample(true,true,1),Is.EqualTo(GripGate.Edge.None));
            Assert.That(gate.Sample(true,false,.13),Is.EqualTo(GripGate.Edge.None));
            Assert.That(gate.Sample(true,true,.01),Is.EqualTo(GripGate.Edge.Press));
        }
        [Test]
        public void PauseAndEditHaveDifferentReplaySemantics()
        {
            var session = new Session(); Check(session); Edit(session,.24); session.Preview(); session.Tick(3);
            session.PauseOrContinue(); session.Tick(3);
            Assert.That(session.Draft.elapsed,Is.EqualTo(3));
            session.PauseOrContinue(); session.Tick(1);
            Assert.That(session.Draft.elapsed,Is.EqualTo(4));
            session.Edit(); Assert.That(session.Draft.elapsed,Is.Zero);
            Assert.That(session.Plan.EvaluateAt(0).Attached,Is.False);
        }
        [Test]
        public void LifecycleIsIdempotentAndNeverAutoResumes()
        {
            var session = new Session(); Check(session); Edit(session,.24); session.Preview(); session.Tick(3);
            session.Suspend(); long saved = session.SaveVersion; session.Suspend();
            Assert.That(session.SaveVersion,Is.EqualTo(saved));
            session.Resume(); session.Tick(3);
            Assert.That(session.Draft.workState,Is.EqualTo(WorkState.Paused));
            Assert.That(session.Draft.elapsed,Is.EqualTo(3));
        }
        [Test]
        public void ColdLoadRevalidatesPausedReplayAndFingerprintMismatchResets()
        {
            var session = new Session(); Check(session); Edit(session,.24); session.Preview(); session.Tick(3); session.Suspend();
            var snapshot = SaveStore.Decode(SaveStore.Encode(session.Snapshot));
            var restored = new Session(snapshot); Check(restored);
            Assert.That(restored.Draft.workState,Is.EqualTo(WorkState.Paused));
            Assert.That(restored.Draft.elapsed,Is.EqualTo(3));
            snapshot.taskDrafts[0].height=.25;
            var changed = new Session(snapshot); Check(changed);
            Assert.That(changed.Draft.workState,Is.EqualTo(WorkState.Editing));
            Assert.That(changed.Draft.elapsed,Is.Zero);
        }
        [Test]
        public void SecondColdLaunchDuringRevalidationPreservesPausedProgress()
        {
            var session = new Session(); Check(session); Edit(session,.24);
            session.Preview(); session.Tick(3); session.Suspend();
            var pending = new Session(SaveStore.Decode(SaveStore.Encode(session.Snapshot)));
            Assert.That(pending.Validation,Is.Null);
            var restored = new Session(SaveStore.Decode(SaveStore.Encode(pending.Snapshot)));
            Check(restored); restored.Tick(2);
            Assert.That(restored.Draft.workState,Is.EqualTo(WorkState.Paused));
            Assert.That(restored.Draft.elapsed,Is.EqualTo(3));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void EditDuringRestoreCannotBeOverriddenByPendingValidation(bool completed)
        {
            var session = new Session(); Check(session); Edit(session,.24);
            session.Preview(); session.Tick(completed ? CompiledTrajectory.Duration : 3); session.Suspend();
            var restored = new Session(SaveStore.Decode(SaveStore.Encode(session.Snapshot)));
            restored.Edit(); Check(restored);
            Assert.That(restored.Draft.workState,Is.EqualTo(WorkState.Editing));
            Assert.That(restored.Draft.elapsed,Is.Zero);
            Assert.That(restored.Draft.planFingerprint,Is.Null);
        }
        [Test]
        public void CompletionRequiresReplayAndDetachesAtEvaluatedTcp()
        {
            var session = new Session(); Check(session); Edit(session,.24);
            Assert.That(session.Draft.workState,Is.Not.EqualTo(WorkState.Completed));
            session.Preview(); session.Tick(CompiledTrajectory.Duration);
            Assert.That(session.Draft.workState,Is.EqualTo(WorkState.Completed));
            Pose released = session.Plan.EvaluateAt(9.2);
            Point expected = session.Plan.EvaluateAt(9).Tcp+new Point(0,-session.Task.AttachmentDrop);
            Assert.That((released.Payload-expected).Length,Is.LessThan(1e-10));
            Assert.That(released.Attached,Is.False);
        }
        [Test]
        public void CompletedWorkReopensAtRestWithoutLosingResult()
        {
            var session=new Session(); Check(session); Edit(session,.24);
            session.Preview(); session.Tick(CompiledTrajectory.Duration);
            var restored=new Session(SaveStore.Decode(SaveStore.Encode(session.Snapshot)));
            Check(restored); restored.Tick(1);
            Assert.That(restored.Draft.workState,Is.EqualTo(WorkState.Completed));
            Assert.That(restored.Draft.elapsed,Is.EqualTo(CompiledTrajectory.Duration));
            restored.Edit(); Assert.That(restored.Draft.elapsed,Is.Zero);
        }
        [Test]
        public void FailedWriteCannotLaterBecomeSaved()
        {
            string file=Path.Combine(Path.GetTempPath(),"GhostLab-file-"+Guid.NewGuid().ToString("N"));
            File.WriteAllText(file,"occupied");
            try
            {
                var queue=new SaveQueue(new SaveStore(file));
                queue.Request(new SessionSnapshot());
                for(int i=0;i<100 && queue.Status=="Saving";i++)
                { System.Threading.Thread.Sleep(5); queue.Pump(); }
                Assert.That(queue.Status,Is.EqualTo("Save failed"));
                queue.Pump(); queue.Pump();
                Assert.That(queue.Status,Is.EqualTo("Save failed"));
            }
            finally { File.Delete(file); }
        }
        [Test]
        public void PresetsPreserveIndependentDrafts()
        {
            var session = new Session(); Check(session); Edit(session,.24);
            session.SwitchPreset(); Check(session); Edit(session,.28);
            session.SwitchPreset(); Check(session); Assert.That(session.Draft.height,Is.EqualTo(.24));
            session.SwitchPreset(); Check(session); Assert.That(session.Draft.height,Is.EqualTo(.28));
        }
        [Test]
        public void PlacementRoundTripDoesNotChangeCanonicalPath()
        {
            var go = new GameObject();
            try
            {
                go.transform.SetPositionAndRotation(new Vector3(3,.7f,-2),Quaternion.Euler(0,65,0));
                go.transform.localScale = Vector3.one*.75f;
                Vector3 canonical = new Vector3(.35f,.24f,0);
                Assert.That(Vector3.Distance(canonical,go.transform.InverseTransformPoint(go.transform.TransformPoint(canonical))),Is.LessThan(1e-6));
                var session=new Session(); string fingerprint=session.Plan.Fingerprint;
                session.Snapshot.placement.heightOffset=.1; session.PlacementChanged();
                Assert.That(session.Plan.Fingerprint,Is.EqualTo(fingerprint));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
        [Test]
        public void CorruptionUnknownSchemaAndInvalidNumbersRecover()
        {
            string dir=Path.Combine(Path.GetTempPath(),"GhostLab-test-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new SaveStore(dir); var snapshot=new SessionSnapshot();
                string initial=SaveStore.Encode(snapshot);
                store.Write(initial);
                snapshot.taskDrafts[0].height=snapshot.taskDrafts[0].committedHeight=.24;
                store.Write(SaveStore.Encode(snapshot));
                File.WriteAllText(store.CurrentPath,"{broken");
                Assert.That(store.Load(out string notice).taskDrafts[0].height,Is.EqualTo(.10));
                Assert.That(notice,Does.Contain("Recovered"));
                Assert.Throws<InvalidDataException>(()=>SaveStore.Decode(initial.Replace("\"schemaVersion\": 2","\"schemaVersion\": 99")));
                Assert.Throws<InvalidDataException>(()=>SaveStore.Decode("{\"schemaVersion\":1,\"selectedTask\":0,\"placement\":7,\"taskDrafts\":[3,4]}"));
                snapshot.taskDrafts[0].height=double.NaN;
                Assert.Throws<InvalidDataException>(()=>SaveStore.Encode(snapshot));
                Assert.That(Directory.GetFiles(dir,"*.unreadable-*").Length,Is.GreaterThan(0));
            }
            finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
        }
    }
}
