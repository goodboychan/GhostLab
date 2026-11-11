using System;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace GhostLab.Tests
{
    public sealed class SchemaMigrationTests
    {
        static JObject Legacy(SessionSnapshot snapshot)
        {
            JObject json = JObject.Parse(SaveStore.Encode(snapshot));
            json["schemaVersion"] = 1;
            json.Remove("sourceMode"); json.Remove("selectedRunId"); json.Remove("recordedPlaybackSeconds");
            return json;
        }

        static void Check(Session session) => session.AcceptValidation(session.Plan, new TrajectoryValidator(session.Plan).Run());

        [Test]
        public void BothCompletedPlansFromTheActualLegacyQuestSaveCanReopen()
        {
            var source = new SessionSnapshot { selectedTask = 1 };
            double[] heights = { .28244802951812742, .24988511800765992 };
            string[] identities = {
                "2230F715DA0B19C61C1BBA8E1A22986FFCE484B916194FADFD9D0A178F0F4D94",
                "6C63808A4BB2FED702F5FA61B796016C6D37AAE9EAD8A2FEB93214FA1DDA2D3C"
            };
            for (int i=0;i<2;i++)
            {
                var draft = source.taskDrafts[i];
                draft.height = draft.committedHeight = heights[i];
                draft.workState = WorkState.Completed; draft.elapsed = 10.5;
                draft.planFingerprint = identities[i];
            }
            var session = new Session(SaveStore.Decode(Legacy(source).ToString()));
            Check(session);
            Assert.That(session.Draft.workState,Is.EqualTo(WorkState.Completed));
            session.SwitchPreset(); Check(session);
            Assert.That(session.Draft.workState,Is.EqualTo(WorkState.Completed));
            Assert.That(session.Draft.elapsed,Is.EqualTo(10.5));
        }

        [Test]
        public void LegacyMigrationPreservesBothDraftsRecoveryHistoryAndPlacement()
        {
            var source = new SessionSnapshot { selectedTask = 1 };
            source.taskDrafts[0].height = .247;
            source.taskDrafts[0].committedHeight = .22;
            source.taskDrafts[0].recoveredDraft = true;
            source.taskDrafts[0].revision = 18;
            source.taskDrafts[0].tutorialSeen = true;
            source.taskDrafts[0].undo.Add(new UndoRecord(.19, .18, true));
            source.taskDrafts[1].height = source.taskDrafts[1].committedHeight = .28;
            source.taskDrafts[1].workState = WorkState.Paused;
            source.taskDrafts[1].elapsed = 3.5;
            source.taskDrafts[1].planFingerprint = new CompiledTrajectory(new RobotDefinition(),
                TaskDefinition.Preset(1), .28, 0).Fingerprint;
            source.placement.heightOffset = .1;
            source.placement.distanceOffset = -.05;
            source.placement.displayScale = .8;
            JObject legacy = Legacy(source);

            SessionSnapshot migrated = SaveStore.Decode(legacy.ToString());

            Assert.That(migrated.schemaVersion, Is.EqualTo(2));
            Assert.That(migrated.sourceMode, Is.EqualTo("Simulation"));
            Assert.That(migrated.selectedRunId, Is.Null);
            Assert.That(migrated.recordedPlaybackSeconds, Is.Zero);
            JObject encoded = JObject.Parse(SaveStore.Encode(migrated));
            Assert.That(JToken.DeepEquals(legacy["taskDrafts"], encoded["taskDrafts"]), Is.True);
            Assert.That(JToken.DeepEquals(legacy["placement"], encoded["placement"]), Is.True);
            Assert.That(migrated.selectedTask, Is.EqualTo(1));

            var restored = new Session(migrated); Check(restored); restored.Tick(1);
            Assert.That(restored.Draft.workState, Is.EqualTo(WorkState.Paused));
            Assert.That(restored.Draft.elapsed, Is.EqualTo(3.5));
        }

        [Test]
        public void LegacyExtensionsCannotRestoreRecordedOrPhysicalExecutionIntent()
        {
            JObject legacy = Legacy(new SessionSnapshot());
            legacy["sourceMode"] = "Live";
            legacy["selectedRunId"] = "untrusted-old-run";
            legacy["recordedPlaybackSeconds"] = 5;
            legacy["executionRequest"] = new JObject { ["runOnRobot"] = true };
            legacy["commandQueue"] = new JArray("move");
            SessionSnapshot migrated = SaveStore.Decode(legacy.ToString());
            string result = SaveStore.Encode(migrated);
            Assert.That(migrated.sourceMode, Is.EqualTo("Simulation"));
            Assert.That(migrated.selectedRunId, Is.Null);
            Assert.That(migrated.recordedPlaybackSeconds, Is.Zero);
            Assert.That(result, Does.Not.Contain("executionRequest"));
            Assert.That(result, Does.Not.Contain("commandQueue"));
        }

        [Test]
        public void RecordedSelectionAndCursorRoundTripWithoutExecutionState()
        {
            var session = new Session();
            session.SelectRecordedRun("recorded-run-1");
            session.SetRecordedPlaybackPosition(4.25);
            JObject json = JObject.Parse(SaveStore.Encode(session.Snapshot));
            json["recordedPlaybackPlaying"] = true;
            json["executionRequest"] = new JObject { ["requestId"] = "never-restore" };
            SessionSnapshot restored = SaveStore.Decode(json.ToString());
            Assert.That(restored.sourceMode, Is.EqualTo("Recorded"));
            Assert.That(restored.selectedRunId, Is.EqualTo("recorded-run-1"));
            Assert.That(restored.recordedPlaybackSeconds, Is.EqualTo(4.25));
            string encoded = SaveStore.Encode(restored);
            Assert.That(encoded, Does.Not.Contain("recordedPlaybackPlaying"));
            Assert.That(encoded, Does.Not.Contain("executionRequest"));
        }

        [TestCase("sourceMode")]
        [TestCase("selectedRunId")]
        [TestCase("recordedPlaybackSeconds")]
        public void IncompleteVersionTwoMetadataIsRejected(string field)
        {
            JObject json = JObject.Parse(SaveStore.Encode(new SessionSnapshot()));
            json.Remove(field);
            Assert.Throws<InvalidDataException>(() => SaveStore.Decode(json.ToString()));
        }

        [Test]
        public void RecordedMetadataRejectsUnknownSourceMissingRunAndInvalidTimes()
        {
            var snapshot = new SessionSnapshot { sourceMode = "Live" };
            Assert.Throws<InvalidDataException>(() => SaveStore.Encode(snapshot));
            snapshot.sourceMode = "Recorded";
            Assert.Throws<InvalidDataException>(() => SaveStore.Encode(snapshot));
            snapshot.selectedRunId = "recorded-run-1";
            foreach (double invalid in new[] { -1.0, double.NaN, double.PositiveInfinity })
            {
                snapshot.recordedPlaybackSeconds = invalid;
                Assert.Throws<InvalidDataException>(() => SaveStore.Encode(snapshot));
            }
        }

        [Test]
        public void SourceSwitchPreservesDemoDraftPausesPreviewAndRejectsLateValidation()
        {
            var session = new Session(); Check(session);
            session.BeginDrag(); session.Move(.24); session.Release(); Check(session);
            session.Preview(); session.Tick(2);
            CompiledTrajectory oldPlan = session.Plan;
            ValidationReport oldReport = session.Validation;
            int historyCount = session.Draft.undo.Count;

            session.SelectRecordedRun("recorded-run-1");
            session.Tick(3);
            Assert.That(session.Draft.height, Is.EqualTo(.24));
            Assert.That(session.Draft.undo.Count, Is.EqualTo(historyCount));
            Assert.That(session.Draft.elapsed, Is.EqualTo(2));
            Assert.That(session.Draft.workState, Is.EqualTo(WorkState.Paused));
            Assert.That(session.CanEdit, Is.False);
            Assert.That(session.AcceptValidation(oldPlan, oldReport), Is.False);
            session.SetRecordedPlaybackPosition(5.5);
            session.ShowSimulation();
            Assert.That(session.AcceptValidation(oldPlan, oldReport), Is.False);
            Check(session);
            Assert.That(session.Draft.workState, Is.EqualTo(WorkState.Paused));
            session.SelectRecordedRun("recorded-run-1");
            Assert.That(session.Snapshot.recordedPlaybackSeconds, Is.EqualTo(5.5));
            session.SelectRecordedRun("recorded-run-2");
            Assert.That(session.Snapshot.recordedPlaybackSeconds, Is.Zero);
        }

        [Test]
        public void SourceSwitchPreservesInterruptedDragForLaterUndo()
        {
            var session = new Session(); Check(session);
            session.BeginDrag(); session.Move(.24);
            session.SelectRecordedRun("recorded-run-1");
            Assert.That(session.Dragging, Is.False);
            Assert.That(session.Draft.recoveredDraft, Is.True);
            Assert.That(session.Draft.committedHeight, Is.EqualTo(.10));
            session.ShowSimulation(); Check(session); session.Undo();
            Assert.That(session.Draft.height, Is.EqualTo(.10));
        }

        [Test]
        public void FutureSchemaIsPreservedWhenOlderAppLoadsAndAutosaves()
        {
            string directory = Path.Combine(Path.GetTempPath(), "GhostLab-schema-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SaveStore(directory);
                store.Write(SaveStore.Encode(new SessionSnapshot()));
                File.Copy(store.CurrentPath, Path.Combine(directory, "session.previous.json"));
                JObject future = JObject.Parse(File.ReadAllText(store.CurrentPath));
                future["schemaVersion"] = 99;
                future["unknownFutureData"] = "preserve exactly";
                string original = future.ToString();
                File.WriteAllText(store.CurrentPath, original);
                SessionSnapshot loaded = store.Load(out string notice);
                Assert.That(notice, Does.Contain("newer"));
                Assert.That(loaded.schemaVersion, Is.EqualTo(2));
                Assert.Throws<InvalidDataException>(() => store.Write(SaveStore.Encode(loaded)));
                Assert.That(File.ReadAllText(store.CurrentPath), Is.EqualTo(original));
                Assert.That(File.Exists(Path.Combine(directory, "session.tmp")), Is.False);
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void WritingLegacyPayloadUpgradesItAndKeepsOriginalAsBackup()
        {
            string directory = Path.Combine(Path.GetTempPath(), "GhostLab-schema-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                var store = new SaveStore(directory);
                var snapshot = new SessionSnapshot();
                snapshot.taskDrafts[0].height = snapshot.taskDrafts[0].committedHeight = .24;
                string legacy = Legacy(snapshot).ToString();
                File.WriteAllText(store.CurrentPath, legacy);
                store.Write(legacy);
                Assert.That((int)JObject.Parse(File.ReadAllText(store.CurrentPath))["schemaVersion"], Is.EqualTo(2));
                Assert.That(File.ReadAllText(Path.Combine(directory, "session.previous.json")), Is.EqualTo(legacy));
                Assert.That(store.Load(out _).taskDrafts[0].height, Is.EqualTo(.24));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }
    }
}
