#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GhostLab.Tests
{
    public sealed class RecordedWorkbenchTests
    {
        [Serializable] sealed class FixtureNoteReply
        {public int version=1;public string model="fixture-model";public MotionLine[] lines;}
        string saveDirectory;
        GhostLabApp app;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "GhostLab-recorded-" + Guid.NewGuid().ToString("N"));
            GhostLabApp.StorageOverrideForTests = saveDirectory;
            GhostLabApp.StartInSimulationForTests = true;
            yield return ReloadScene();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            while (app && !app.StorageProbe.IsCompleted) yield return null;
            if (app) UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
            GhostLabApp.StorageOverrideForTests = null;
            GhostLabApp.StartInSimulationForTests = false;
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
            if (firstRunDirectory != null && Directory.Exists(firstRunDirectory)) Directory.Delete(firstRunDirectory, true);
            firstRunDirectory = null;
        }

        string firstRunDirectory;
        bool Visible(string id) => app.view.Buttons.Find(b => b.Id == id).Surface.gameObject.activeSelf;

        [UnityTest] public IEnumerator FreshInstallOpensTheExampleNotesInsteadOfTheSimulation()
        {
            firstRunDirectory = Path.Combine(Path.GetTempPath(), "GhostLab-first-run-" + Guid.NewGuid().ToString("N"));
            GhostLabApp.StorageOverrideForTests = firstRunDirectory;
            GhostLabApp.StartInSimulationForTests = false;
            yield return ReloadScene();
            Assert.That(app.Model.IsRecorded, Is.True, "A first launch must not start in the DemoArm simulation");
            Assert.That(app.Recording.RunId, Is.EqualTo("rollout_main012_1008_004335"));
            Assert.That(app.view.ShelfVisible, Is.True);
            Assert.That(Visible("Review moment 0") && Visible("Review moment 1"), Is.True);
            Assert.That(app.view.Table.Find("Task title").GetComponent<TMPro.TextMeshPro>().text, Does.Contain("Can to coaster"));
            Assert.That(app.view.LiveAvailable, Is.False, "Only a lab-paired headset shows Live monitor");
            Tap("Review moment 0"); yield return null;
            Assert.That(app.Recording.Moment, Is.EqualTo(RecordedPlayback.MomentPhase.Selected));
            Assert.That(app.Recording.Playing, Is.False);
        }

        [UnityTest] public IEnumerator SelectedTipSpanIsNotDrawnAgainUnderTheFullPath()
        {
            firstRunDirectory = Path.Combine(Path.GetTempPath(), "GhostLab-first-run-" + Guid.NewGuid().ToString("N"));
            GhostLabApp.StorageOverrideForTests = firstRunDirectory;
            GhostLabApp.StartInSimulationForTests = false;
            yield return ReloadScene();
            Tap("Review moment 0"); yield return null; yield return null;
            Assert.That(app.Recording.Moment, Is.EqualTo(RecordedPlayback.MomentPhase.Selected));
            var trail = app.view.Table.Find("FK tip trail");
            LineRenderer[] lines = trail.GetComponentsInChildren<LineRenderer>(false);
            var selected = Array.FindAll(lines, l => l.name == "Selected path span");
            var context = Array.FindAll(lines, l => l.name.StartsWith("Measured path span", StringComparison.Ordinal));
            Assert.That(selected.Length, Is.GreaterThan(0));
            Assert.That(context.Length, Is.GreaterThan(0), "The rest of the path stays visible as context");
            int joins = 0;
            foreach (var span in selected)
            {
                var s = new Vector3[span.positionCount]; span.GetPositions(s);
                foreach (var line in context)
                {
                    var c = new Vector3[line.positionCount]; line.GetPositions(c);
                    // Context lines may only touch the selection at its two end points.
                    float closest = float.MaxValue;
                    for (int i = 1; i < s.Length - 1; i++)
                        foreach (var p in c) closest = Mathf.Min(closest, (p - s[i]).sqrMagnitude);
                    Assert.That(closest, Is.GreaterThan(1e-12f), "Overlapping ribbons depth-fight on Quest");
                    if (Vector3.Distance(c[c.Length - 1], s[0]) < 1e-6f) joins++;
                    if (Vector3.Distance(c[0], s[s.Length - 1]) < 1e-6f) joins++;
                }
            }
            Assert.That(joins, Is.EqualTo(2), "The context trace meets the selection on both sides");
        }

        Vector3 Face(string id, float depth, float sideways = 0)
        {
            var surface = app.view.Buttons.Find(b => b.Id == id).Surface;
            return app.view.Table.TransformPoint(surface.localPosition+new Vector3(sideways,0,-.012f+depth));
        }

        [UnityTest] public IEnumerator FingertipPressFromTheFrontActivatesOncePerPush()
        {
            Tap("Recorded run"); yield return null;
            app.OnPoke(0,true,Face("Record more",-.02f)); yield return null;
            app.OnPoke(0,true,Face("Record more",.012f)); yield return null;
            Assert.That(Visible("Simulation"), Is.True, "A push through the front face presses the button");
            app.OnPoke(0,true,Face("Record more",.016f)); yield return null;
            app.OnPoke(0,true,Face("Record more",.010f)); yield return null;
            Assert.That(Visible("Simulation"), Is.True, "Staying pressed does not repeat");
            app.OnPoke(0,true,Face("Record more",-.02f)); yield return null;
            app.OnPoke(0,true,Face("Record more",.012f)); yield return null;
            Assert.That(Visible("Simulation"), Is.False, "Backing out and pushing again presses again");
        }

        [UnityTest] public IEnumerator PinchRightAfterAFingerPressDoesNotActivateTwice()
        {
            // Reaching to pinch pushes the index tip through the plate; one touch must toggle once.
            Tap("Recorded run"); yield return null;
            app.OnPoke(0,true,Face("Record more",-.02f)); yield return null;
            app.OnPoke(0,true,Face("Record more",.012f)); yield return null;
            Assert.That(Visible("Simulation"), Is.True);
            Tap("Record more"); yield return null;
            Assert.That(Visible("Simulation"), Is.True, "The pinch on the same touch is ignored");
            app.OnPoke(0,false,default); yield return null;
            yield return new WaitForSecondsRealtime(.6f);
            Tap("Record more"); yield return null;
            Assert.That(Visible("Simulation"), Is.False, "A later pinch works again");
        }

        [UnityTest] public IEnumerator FingertipThatJumpsThroughTheThinPlateStillPresses()
        {
            // Hand tracking can move a fast finger several centimetres between samples, past the plate.
            Tap("Recorded run"); yield return null;
            app.OnPoke(0,true,Face("Record more",-.05f)); yield return null;
            app.OnPoke(0,true,Face("Record more",.05f,.006f)); yield return null;
            Assert.That(Visible("Simulation"), Is.True);
        }

        [UnityTest] public IEnumerator FingertipThatSlidesInOrPinchesDoesNotPress()
        {
            Tap("Recorded run"); yield return null;
            float halfWidth = app.view.Buttons.Find(b => b.Id == "Record more").Surface.localScale.x*.5f;
            app.OnPoke(0,true,Face("Record more",.012f,halfWidth+.03f)); yield return null;
            app.OnPoke(0,true,Face("Record more",.012f)); yield return null;
            Assert.That(Visible("Simulation"), Is.False, "Entering sideways is not a press");
            app.OnPoke(0,true,Face("Record more",-.02f)); yield return null;
            app.OnHandInput(0,true,true,Face("Record more",-.05f),GripGate.Edge.None);
            app.OnPoke(0,true,Face("Record more",.012f)); yield return null;
            Assert.That(Visible("Simulation"), Is.False, "A pinching hand does not press by touch");
            app.OnHandInput(0,true,false,Face("Record more",-.05f),GripGate.Edge.None);
            app.OnPoke(0,false,default); yield return null;
            app.OnPoke(0,true,Face("Record more",-.02f)); yield return null;
            app.OnPoke(0,true,Face("Record more",.012f)); yield return null;
            Assert.That(Visible("Simulation"), Is.True);
        }

        [UnityTest] public IEnumerator TrackedPoseJitterDoesNotDropAPushAndHoverFollowsTheFingertip()
        {
            Tap("Recorded run");yield return null;
            var gate=new PointingGate();
            // The pinch midpoint points at a different control. Push feedback must ignore it.
            app.OnHandInput(0,true,false,Face("Record back",-.02f),GripGate.Edge.None);
            for(int i=0;i<3;i++)app.OnPoke(0,gate.Sample(true,false,1.8,1.3,1.3,.06,.015),Face("Record more",-.03f));
            yield return null;
            Assert.That(app.view.UsesPokePointer(0),Is.True);
            Assert.That(app.view.HoverTarget,Is.EqualTo("Record more"));
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Record back").Hovered,Is.False);
            Assert.That(app.view.Table.Find("Instruction").GetComponent<TMPro.TextMeshPro>().text,Does.Contain("Ready to press"));
            for(int i=0;i<7;i++)
            {
                bool ready=gate.Sample(true,false,1.8,1.72,1.3,.06,.015);
                app.OnPoke(0,ready,Face("Record more",-.015f+i*.004f));
            }
            yield return null;
            Assert.That(Visible("Simulation"),Is.True,"An intentional push survives the 105 ms curl excursion");
            Assert.That(app.view.PointerHeld(0),Is.True);
            Assert.That(app.view.Table.Find("Instruction").GetComponent<TMPro.TextMeshPro>().text,Does.Contain("Pull your finger back"));
        }

        [UnityTest] public IEnumerator APressedFingerMustWithdrawEvenAfterPoseLossOrFaceJitter()
        {
            Tap("Recorded run");yield return null;
            app.OnPoke(0,true,Face("Record more",-.02f));app.OnPoke(0,true,Face("Record more",.012f));yield return null;
            foreach(float depth in new[]{.001f,-.004f,.012f})app.OnPoke(0,true,Face("Record more",depth));
            yield return null;Assert.That(Visible("Simulation"),Is.True);
            app.OnPoke(0,false,default);
            app.OnPoke(0,true,Face("Record more",-.004f));app.OnPoke(0,true,Face("Record more",.012f));
            yield return null;Assert.That(Visible("Simulation"),Is.True,"Reacquiring a finger at the face cannot press twice");
            app.OnPoke(0,true,Face("Record more",-.02f));app.OnPoke(0,true,Face("Record more",.012f));
            yield return null;Assert.That(Visible("Simulation"),Is.False);
        }

        [UnityTest] public IEnumerator TrackingLossCancelsTheApproachInsteadOfPressingOnRecovery()
        {
            Tap("Recorded run");yield return null;
            var gate=new PointingGate();
            for(int i=0;i<3;i++)app.OnPoke(1,gate.Sample(true,false,1.8,1.3,1.3,.06,.015),Face("Record more",-.02f));
            app.OnPoke(1,gate.Sample(false,false,1.8,1.3,1.3,.06,.015),default);
            for(int i=0;i<4;i++)app.OnPoke(1,gate.Sample(true,false,1.8,1.3,1.3,.06,.015),Face("Record more",.012f));
            yield return null;Assert.That(Visible("Simulation"),Is.False);
            Assert.That(app.view.PointerReady(1),Is.False);
        }

        [UnityTest] public IEnumerator AnotherHandCannotPushWhileTheFirstPressIsHeld()
        {
            Tap("Recorded run");yield return null;
            app.OnPoke(0,true,Face("Record more",-.02f));app.OnPoke(0,true,Face("Record more",.012f));yield return null;
            app.OnPoke(1,true,Face("Record more",-.02f));app.OnPoke(1,true,Face("Record more",.012f));yield return null;
            Assert.That(Visible("Simulation"),Is.True);
            app.OnPoke(0,false,default);
            app.OnPoke(1,true,Face("Record more",-.02f));app.OnPoke(1,true,Face("Record more",.012f));yield return null;
            Assert.That(Visible("Simulation"),Is.False);
        }

        [UnityTest] public IEnumerator PushReplaysThenRequiresANewPushToSaveTheMoment()
        {
            Tap("Try motion notes");yield return null;
            app.OnPoke(1,true,Face("Review moment 0",-.02f));app.OnPoke(1,true,Face("Review moment 0",.012f));yield return null;
            Assert.That(app.Recording.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.Selected));
            app.OnPoke(1,true,Face("Record play",-.02f));app.OnPoke(1,true,Face("Record play",.012f));yield return null;
            Assert.That(app.Recording.Playing,Is.True);
            app.Recording.Tick(20);yield return null;
            Assert.That(app.Recording.Elapsed,Is.EqualTo(5.4084).Within(.00001));
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Record play").Label.text,Is.EqualTo("Save this moment"));
            app.OnPoke(1,true,Face("Record play",.012f));yield return null;
            var store=new ReviewStore(saveDirectory);
            Assert.That(store.List(out _),Is.Empty,"Holding the replay button must not save automatically");
            app.OnPoke(1,true,Face("Record play",-.02f));app.OnPoke(1,true,Face("Record play",.012f));yield return null;
            Assert.That(store.List(out _).Count,Is.EqualTo(1));
            Assert.That(store.List(out _)[0].moment.Title,Is.EqualTo("Gripper reversal · 4.21s"));
        }

        [UnityTest] public IEnumerator SimulationAndMetaLoopWaitBehindMore()
        {
            Assert.That(Visible("Live monitor"), Is.False, "An unpaired headset hides Live monitor");
            Tap("Recorded run"); yield return null;
            Assert.That(Visible("Simulation") || Visible("Record loop"), Is.False);
            Assert.That(Visible("Record play") && Visible("Record more"), Is.True);
            Tap("Record more"); yield return null;
            Assert.That(Visible("Simulation") && Visible("Record loop"), Is.True);
            Assert.That(Visible("Record play"), Is.False);
            Assert.That(app.view.Buttons.Find(b => b.Id == "Record more").Label.text, Is.EqualTo("Back"));
            Tap("Record more"); yield return null;
            Assert.That(Visible("Simulation"), Is.False);
            Assert.That(Visible("Record play"), Is.True);
            Tap("Record more"); yield return null; Tap("Simulation"); yield return null;
            Assert.That(app.Model.IsSimulation, Is.True);
        }
        [UnityTest] public IEnumerator ReviewGuideFollowsTheMomentAndStaysCompletedAfterAnOfflineRestart()
        {
            Tap("Try motion notes");yield return null;
            Assert.That(app.view.ReviewGuideVisible);Assert.That(app.view.ReviewGuideStep,Is.EqualTo(0));
            Capture(app.headCamera,"Editor-guide-"+Application.version+".png");
            Tap("Review moment 0");yield return null;
            Assert.That(app.view.ReviewGuideStep,Is.EqualTo(1));
            Tap("Record play");yield return null;app.Recording.Tick(3.3);yield return null;
            Capture(app.headCamera,"Editor-focus-"+Application.version+".png");
            app.Recording.Tick(20);yield return null;
            Assert.That(app.view.ReviewGuideStep,Is.EqualTo(2));
            Assert.That(app.Model.Snapshot.reviewGuideCompleted,Is.False);
            Tap("Record play");yield return null;yield return null;
            Assert.That(app.view.ReviewGuideStep,Is.EqualTo(3));
            Assert.That(app.view.Table.Find("Validation").GetComponent<TMPro.TextMeshPro>().text,Is.EqualTo("Saved on this headset"));
            Assert.That(new ReviewStore(saveDirectory).List(out _).Count,Is.EqualTo(1));
            Capture(app.headCamera,"Editor-guide-saved-"+Application.version+".png");
            Tap("Review card");yield return null;
            Assert.That(app.view.ReviewGuideStep,Is.EqualTo(4));
            Assert.That(app.Model.Snapshot.reviewGuideCompleted,Is.True);
            Assert.That(app.Recording.Elapsed,Is.EqualTo(4.2084).Within(.00001));
            yield return WaitForSave();yield return ReloadScene();
            Assert.That(app.Model.Snapshot.reviewGuideCompleted,Is.True);
            Tap("Record notes demo");yield return null;
            Assert.That(app.view.ReviewGuideVisible,Is.False);
        }
        [UnityTest] public IEnumerator InterruptedReplayCannotCompleteTheReviewGuideOrSaveAMoment()
        {
            Tap("Try motion notes");yield return null;
            Tap("Review moment 0");yield return null;Tap("Record play");yield return null;
            app.Recording.SetSuspended(true);app.Recording.SetSuspended(false);yield return null;
            Assert.That(app.Model.Snapshot.reviewGuideCompleted,Is.False);
            Assert.That(new ReviewStore(saveDirectory).List(out _),Is.Empty);
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Record play").Label.text,Is.Not.EqualTo("Save this moment"));
        }

        IEnumerator ReloadScene(string expectedSource="Recorded")
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/GhostLab/Scenes/GhostLabMain.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            app = UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            float deadline = Time.realtimeSinceStartup + 15;
            while ((app.Model == null || (app.Model.IsSimulation && app.Model.Validation == null)) &&
                Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(app.Model, Is.Not.Null);
            Assert.That(app.Recording, Is.Not.Null, "The actual bundled recording and model must load");
            Assert.That(app.Recording.SourceType, Is.EqualTo(expectedSource));
            Assert.That(app.view.RecordedAvailable, Is.True);
            yield return null;
        }

        IEnumerator WaitForSave()
        {
            yield return null;
            float deadline = Time.realtimeSinceStartup + 8;
            while (app.SaveStatus != "Saved" && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(app.SaveStatus, Is.EqualTo("Saved"));
        }

        void Tap(string id, int hand = 0)
        {
            WorkbenchView.HandButton button = app.view.Buttons.Find(candidate => candidate.Id == id);
            Assert.That(button, Is.Not.Null);
            Assert.That(button.Enabled, Is.True, id);
            Vector3 world = button.Surface.position;
            Assert.That(app.view.Hit(world), Is.EqualTo(id));
            app.OnHandInput(hand, true, true, world, GripGate.Edge.Press);
            app.OnHandInput(hand, true, false, world, GripGate.Edge.Release);
        }

        [UnityTest] public IEnumerator FirstSampleReviewSavesByHandAndReopensWithoutANetwork()
        {
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Recorded run").Label.text,Is.EqualTo("Review sample"));
            Tap("Recorded run");yield return null;
            Transform handle=app.view.SeekHandle,table=app.view.Table;
            Assert.That(handle.localPosition.y,Is.LessThan(.12f));
            Assert.That(handle.localPosition.z,Is.LessThan(-.23f));
            Assert.That(handle.localScale.y,Is.GreaterThan(handle.localScale.x*2));
            var at=handle.localPosition;at.x=-.12f;
            var point=table.TransformPoint(at);
            app.OnHandInput(0,true,true,point,GripGate.Edge.Press);
            app.OnHandInput(0,true,false,point,GripGate.Edge.Release);
            Tap("Record tools");yield return null;
            Tap("Record in");double start=app.Recording.RangeStart;
            at.x=.04f;point=table.TransformPoint(at);
            app.OnHandInput(1,true,true,point,GripGate.Edge.Press);
            app.OnHandInput(1,true,false,point,GripGate.Edge.Release);
            Tap("Record out");double end=app.Recording.RangeEnd;
            Tap("Record speed");Tap("Review library");yield return null;
            Tap("Review tag");yield return null;
            Tap("Review save");yield return null;
            var card=new ReviewStore(saveDirectory).List(out _)[0];
            Assert.That(card.tag,Is.EqualTo("Recheck"));Assert.That(card.cursor,Is.EqualTo(end));
            yield return WaitForSave();yield return ReloadScene();
            Assert.That(app.Recording.RangeStart,Is.EqualTo(start));Assert.That(app.Recording.RangeEnd,Is.EqualTo(end));
            Assert.That(app.Recording.Speed,Is.EqualTo(.25));Assert.That(app.Recording.Playing,Is.False);
            Tap("Review library");yield return null;
            var saved=app.view.Buttons.Find(b=>b.Id=="Review card");
            var icon=saved.Surface.Find("Saved pose preview").GetComponent<MeshFilter>();
            Assert.That(icon.gameObject.activeInHierarchy && icon.sharedMesh.vertexCount>0);
            Assert.That(saved.Label.text,Does.Contain("0.25x"));
            Mesh firstMesh=icon.sharedMesh; yield return null; Assert.That(icon.sharedMesh,Is.SameAs(firstMesh));
            Tap("Review card");yield return null;
            Assert.That(app.Recording.Elapsed,Is.EqualTo(card.cursor));
            Capture(app.headCamera,"Editor-review-"+Application.version+".png");
        }
        [UnityTest] public IEnumerator FirstUseOfflineMetaCardJumpsToBothMeasuredJointsByHand()
        {
            Tap("Try motion notes");yield return null;
            Assert.That(app.Recording.SourceType,Is.EqualTo("Recorded"));
            Assert.That(app.Recording.Elapsed,Is.EqualTo(9));Assert.That(app.Recording.Playing,Is.False);
            var first=app.view.Buttons.Find(b=>b.Id=="Review moment 0");
            Assert.That(first.Label.text,Does.Contain("4.21s"));Assert.That(first.Label.text,Does.Contain("Gripper"));
            first.Label.ForceMeshUpdate();
            Assert.That(first.Label.textInfo.lineCount,Is.EqualTo(2),"Time/joint and complete observation must fit on two lines");
            var hint=app.view.Table.Find("Instruction").GetComponent<TMPro.TextMeshPro>();
            Assert.That(hint.text,Does.Contain("Meta · Example"));
            Capture(app.headCamera,"Editor-motion-notes-"+Application.version+".png");
            Tap("Review moment 0");yield return null;
            Assert.That(app.Recording.Elapsed,Is.EqualTo(4.2084).Within(.00001));Assert.That(app.Recording.Playing,Is.False);
            Assert.That(app.Recording.RangeStart,Is.EqualTo(3));Assert.That(app.Recording.RangeEnd,Is.EqualTo(17));Assert.That(app.Recording.Speed,Is.EqualTo(.25));
            var model=app.view.Table.Find("Recorded measured SO-101");
            Assert.That(Array.Exists(model.GetComponentsInChildren<MeshRenderer>(),r=>r.HasPropertyBlock() && r.transform.parent.name.Contains("jaw")));
            var target=app.view.Table.Find("Recorded target skeleton");
            Assert.That(target.gameObject.activeSelf,Is.False);
            Tap("Review library");yield return null;
            Assert.That(target.gameObject.activeSelf,Is.True);
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Review moment 1").Label.text,Does.Contain("12.61s"));
            Tap("Review moment 1",1);yield return null;Assert.That(app.Recording.Elapsed,Is.EqualTo(12.6084).Within(.00001));
            Tap("Record play");Assert.That(app.Recording.DisplaySpeed,Is.EqualTo(.25));
            app.Recording.Tick(3.05);yield return null;
            Assert.That(Array.Exists(model.GetComponentsInChildren<MeshRenderer>(),r=>r.HasPropertyBlock()));
            Assert.That(app.view.Table.Find("Validation").GetComponent<TMPro.TextMeshPro>().text,Does.Contain("Wrist bend reversal"));
            app.Recording.Tick(20);yield return null;Assert.That(app.Recording.Elapsed,Is.EqualTo(13.8084).Within(.00001));
            Assert.That(app.view.Table.Find("Validation").GetComponent<TMPro.TextMeshPro>().text,Does.Contain("Replay finished"));
            Assert.That(hint.text,Does.Contain("Stopped at 13.81s"));
            Assert.That(app.Recording.Playing,Is.False);Assert.That(app.Recording.RangeEnd,Is.EqualTo(17));
            Tap("Review library");yield return null;Tap("Review card");yield return null;
            Assert.That(app.Recording.Elapsed,Is.EqualTo(9),"Tapping a note must preserve the saved card cursor");
            Assert.That(new ReviewStore(saveDirectory).List(out _),Is.Empty,"The included example must not be written as a user review");
        }
        [UnityTest] public IEnumerator FrontButtonReplaysThenSavesOnlyTheFinishedMomentAndReopensOffline()
        {
            Tap("Try motion notes");yield return null;Tap("Review moment 0");yield return null;
            var front=app.view.Buttons.Find(b=>b.Id=="Record play");var at=front.Surface.position;
            Assert.That(front.Label.text,Is.EqualTo("Replay moment"));Tap("Record play");yield return null;
            Assert.That(front.Label.text,Is.EqualTo("Pause"));
            app.OnHandInput(1,true,true,at,GripGate.Edge.Press);
            app.Recording.Tick(20);yield return null;
            Assert.That(front.Label.text,Is.EqualTo("Save this moment"));Assert.That(front.Surface.position,Is.EqualTo(at));
            front.Label.ForceMeshUpdate();Assert.That(front.Label.textInfo.lineCount,Is.EqualTo(1));
            app.OnHandInput(1,true,false,at,GripGate.Edge.Release);
            var store=new ReviewStore(saveDirectory);
            Assert.That(store.List(out _),Is.Empty,"Holding Pause across the end must not save");
            Tap("Record play",1);yield return null;
            var cards=store.List(out _);Assert.That(cards.Count,Is.EqualTo(1));var card=cards[0];
            Assert.That(card.moment.Title,Is.EqualTo("Gripper reversal · 4.21s"));
            Assert.That(card.start,Is.EqualTo(3.4084).Within(1e-7));Assert.That(card.end,Is.EqualTo(5.4084).Within(1e-7));
            Assert.That(card.cursor,Is.EqualTo(4.2084));Assert.That(card.speed,Is.EqualTo(.25));
            Assert.That(card.moment.provenance,Is.EqualTo("Meta · Example"));Assert.That(card.moment.model,Is.EqualTo("muse-ember-1.0"));
            Assert.That(card.moment.evidenceStart,Is.EqualTo(3));Assert.That(card.moment.evidenceEnd,Is.EqualTo(17));
            Assert.That(app.view.Table.Find("Validation").GetComponent<TMPro.TextMeshPro>().text,Is.EqualTo("Saved on this headset"));
            var label=app.view.Buttons.Find(b=>b.Id=="Review card").Label;
            Assert.That(label.text,Does.Contain(card.moment.Title).And.Contain("3.41–5.41s").And.Contain("Interest"));
            label.ForceMeshUpdate();Assert.That(label.textInfo.lineCount,Is.EqualTo(2));
            Capture(app.headCamera,"Editor-saved-moment-"+Application.version+".png");
            yield return WaitForSave();yield return ReloadScene();
            Assert.That(app.Recording.Elapsed,Is.EqualTo(card.cursor));Assert.That(app.Recording.RangeEnd,Is.EqualTo(card.end));
            Tap("Review library");yield return null;Tap("Review card");yield return null;
            Assert.That(app.Recording.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.Selected));
            Assert.That(app.Recording.MomentTime,Is.EqualTo(card.cursor));
            Tap("Record play");app.Recording.Tick(20);yield return null;Tap("Record play");yield return null;
            Assert.That(store.List(out _).Count,Is.EqualTo(1));
            Tap("Review card");yield return null;Tap("Record range play");yield return null;
            Assert.That(app.Recording.Playing);Assert.That(app.Recording.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.None));
        }
        [UnityTest] public IEnumerator InvalidPairingKeepsTheSavedCardUsableWithOnDeviceNotes()
        {
            File.WriteAllText(Path.Combine(saveDirectory,"motion-notes-device.json"),"{\"version\":1,\"port\":0}");
            Tap("Recorded run");yield return null;Tap("Record tools");yield return null;
            app.Recording.Seek(2);yield return null;Tap("Record in");app.Recording.Seek(9);yield return null;Tap("Record out");
            Tap("Review library");yield return null;Tap("Review save");yield return null;
            var cue=app.view.Table.Find("Instruction").GetComponent<TMPro.TextMeshPro>();
            Assert.That(cue.text,Does.Contain("On-device analysis"));
            Tap("Review retry");yield return null;Assert.That(cue.text,Does.Contain("On-device analysis"));
            Tap("Review moment 0");yield return null;Assert.That(app.Recording.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.Selected));
        }
        [UnityTest] public IEnumerator EditorMouseClicksTheTimeRowAndTheFrontControlOnTheirOwnPlanes()
        {
            var preview=Type.GetType("GhostLab.Editor.MousePreview, GhostLab.Editor",true);
            var dispatch=preview.GetMethod("Dispatch",BindingFlags.Static|BindingFlags.NonPublic);
            void Click(string id)
            {
                var target=app.view.Buttons.Find(b=>b.Id==id).Surface;
                var ray=new Ray(target.position-app.view.Table.forward*.07f,app.view.Table.forward);
                dispatch.Invoke(null,new object[]{app,ray,true,GripGate.Edge.Press});
                dispatch.Invoke(null,new object[]{app,ray,false,GripGate.Edge.Release});
            }
            Tap("Try motion notes");yield return null;Click("Review moment 0");yield return null;
            Assert.That(app.Recording.Elapsed,Is.EqualTo(4.2084));Click("Record play");yield return null;
            Assert.That(app.Recording.Moment,Is.EqualTo(RecordedPlayback.MomentPhase.Replaying));
        }
        [UnityTest] public IEnumerator EitherHandCanLightHoldCancelAndReleaseATimeWithoutTheOtherHandErasingItsCue()
        {
            Tap("Try motion notes");yield return null;
            var row=app.view.Buttons.Find(b=>b.Id=="Review moment 0");
            var cue=app.view.Table.Find("Timestamp pinch guide/Gesture instruction").GetComponent<TMPro.TextMeshPro>();
            var refresh=typeof(GhostLabApp).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);
            Vector3 here=row.Surface.position,away=app.view.Table.TransformPoint(new Vector3(1,1,1));
            app.OnHandInput(0,true,false,here,GripGate.Edge.None);
            app.OnHandInput(1,false,false,away,GripGate.Edge.None);
            refresh.Invoke(app,null);Assert.That(row.Hovered);
            Assert.That(cue.text,Does.Contain("Touch thumb to index"));
            app.OnHandInput(0,true,true,here,GripGate.Edge.Press);refresh.Invoke(app,null);
            Assert.That(cue.text,Does.Contain("Open your fingers"));Assert.That(app.Recording.Elapsed,Is.EqualTo(9));
            app.OnHandInput(0,true,true,away,GripGate.Edge.None);refresh.Invoke(app,null);
            Assert.That(cue.text,Does.Contain("cancel"));
            app.OnHandInput(0,true,false,away,GripGate.Edge.Release);Assert.That(app.Recording.Elapsed,Is.EqualTo(9));
            app.OnHandInput(1,true,true,here,GripGate.Edge.None);refresh.Invoke(app,null);
            Assert.That(cue.text,Does.Contain("Open your fingers first"));
            app.OnHandInput(1,true,false,here,GripGate.Edge.None);Tap("Review moment 0",1);yield return null;
            Assert.That(app.Recording.Elapsed,Is.EqualTo(4.2084).Within(.00001));Assert.That(cue.gameObject.activeInHierarchy,Is.False);
        }
        [UnityTest] public IEnumerator UserCardJumpRestoresTheOriginalSourceFromAnotherRun()
        {
            Tap("Recorded run");yield return null;Tap("Record tools");yield return null;
            app.Recording.Seek(3.2);yield return null;Tap("Record in");app.Recording.Seek(12.2);yield return null;Tap("Record out");
            Tap("Review library");yield return null;Tap("Review save");yield return null;
            var original=new ReviewStore(saveDirectory).List(out _)[0];
            var facts=MotionEvidence.Extract(app.Recording,original.start,original.end);
            Tap("Record tools");yield return null;Tap("Record more");yield return null;Tap("Record loop");yield return null;
            Assert.That(app.Recording.SourceType,Is.EqualTo("Synthetic"));
            Tap("Review library");yield return null;Tap("Review moment 0");yield return null;
            Assert.That(app.Recording.RunId,Is.EqualTo(original.runId));Assert.That(app.Recording.Elapsed,Is.EqualTo(facts[0].time));
            Assert.That(app.Recording.Playing,Is.False);Assert.That(app.Recording.RangeEnd,Is.EqualTo(original.end));
        }
        [UnityTest] public IEnumerator LateResponseIsPinnedToTheRequestingCardAndReopensOffline()
        {
            Tap("Recorded run");yield return null;Tap("Record tools");yield return null;
            app.Recording.Seek(3.1);yield return null;Tap("Record in");app.Recording.Seek(14);yield return null;Tap("Record out");
            Tap("Review library");yield return null;Tap("Review save");yield return null;
            var card=new ReviewStore(saveDirectory).List(out _)[0];
            var facts=MotionEvidence.Extract(app.Recording,card.start,card.end);
            // Hold A's real request context, switch to B, then deliver a fixture through the production completion coroutine.
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            var notes=typeof(WorkbenchView).GetProperty("Notes",fields).GetValue(app.view);
            var kind=notes.GetType();var pending=kind.GetField("context",fields).GetValue(notes);
            var destination=(string)kind.GetField("path",fields).GetValue(notes);
            Tap("Record tools");yield return null;Tap("Record notes demo");yield return null;
            string initial=app.view.Buttons.Find(b=>b.Id=="Review moment 0").Label.text;
            string payload=Path.Combine(saveDirectory,"response-fixture.json");
            File.WriteAllText(payload,JsonUtility.ToJson(new FixtureNoteReply{lines=MotionEvidence.Local(facts)}));
            var localFile=UnityEngine.Networking.UnityWebRequest.Get(new Uri(payload).AbsoluteUri);
            yield return (IEnumerator)kind.GetMethod("Fetch",fields).Invoke(notes,new object[]{pending,destination,localFile,false});
            Assert.That(File.ReadAllText(destination),Does.Contain(card.id).And.Contain("fixture-model"));
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Review moment 0").Label.text,Is.EqualTo(initial));
            Assert.That(app.Recording.Elapsed,Is.EqualTo(9));Assert.That(app.Recording.Playing,Is.False);
            yield return WaitForSave();yield return ReloadScene();
            Tap("Review library");yield return null;Tap("Review next");yield return null;
            Assert.That(app.view.Table.Find("Instruction").GetComponent<TMPro.TextMeshPro>().text,Does.Contain("Meta"));
            Tap("Review moment 0");yield return null;Assert.That(app.Recording.Elapsed,Is.EqualTo(facts[0].time));
        }
        [UnityTest] public IEnumerator OpenDetailsAndRecenterHaveSeparateScreenSpaceAtSeatedViewpoints()
        {
            Tap("Recorded run");yield return null;Tap("Record details");yield return null;
            var details=app.view.Table.Find("Instruction").GetComponent<RectTransform>();
            var button=app.view.Buttons.Find(b=>b.Id=="Recenter").Surface;
            var corners=new Vector3[4];details.GetWorldCorners(corners);
            Transform head=app.headCamera.transform;var initial=head.position;
            foreach(float shift in new[]{-.07f,0f,.07f})
            {
                head.position=initial+head.right*shift;
                float right=float.NegativeInfinity,left=float.PositiveInfinity;
                foreach(var p in corners) right=Mathf.Max(right,app.headCamera.WorldToViewportPoint(p).x);
                for(int i=0;i<8;i++)
                {
                    var p=button.TransformPoint(new Vector3((i&1)==0?-.5f:.5f,(i&2)==0?-.5f:.5f,(i&4)==0?-.5f:.5f));
                    left=Mathf.Min(left,app.headCamera.WorldToViewportPoint(p).x);
                }
                Assert.That(left-right,Is.GreaterThan(.005f),"Recenter intersects expanded detail text");
            }
            head.position=initial;
            Capture(app.headCamera,"Editor-details-"+Application.version+".png");
        }
        [UnityTest] public IEnumerator RecenterKeepsKeyDirectionAndButtonHitVolume()
        {
            Tap("Recorded run");yield return null;
            var play=app.view.Buttons.Find(b=>b.Id=="Record play");
            Assert.That(play.Surface.localScale,Is.EqualTo(new Vector3(.165f,.054f,.024f)));
            Assert.That(play.Surface.GetComponent<MeshFilter>().sharedMesh.bounds.size.z*.024f,Is.LessThan(.011f));
            Assert.That(app.view.Hit(play.Surface.TransformPoint(new Vector3(.45f,.4f,.4f))),Is.EqualTo(play.Id));
            var keys=app.view.Table.GetComponentsInChildren<Light>();
            Assert.That(keys.Length,Is.EqualTo(1));
            var relative=app.view.Table.InverseTransformDirection(keys[0].transform.forward);
            app.headCamera.transform.rotation=Quaternion.Euler(12,52,0);
            Tap("Recenter");yield return null;
            Assert.That(Vector3.Angle(relative,app.view.Table.InverseTransformDirection(keys[0].transform.forward)),Is.LessThan(.01f));
        }
        [UnityTest] public IEnumerator MetaLoopDrawsClosesScrubsAndRestoresItsOwnDemoCard()
        {
            Tap("Meta loop");yield return null;
            var source=app.Recording;
            Assert.That(source.SourceType,Is.EqualTo("Synthetic"));Assert.That(app.Model.IsLive,Is.False);
            Assert.That(source.Duration,Is.EqualTo(12));Assert.That(source.Playing,Is.True);
            Assert.That(app.view.Table.Find("Task title").GetComponent<TMPro.TextMeshPro>().text,Does.Contain("Simulation"));
            source.Pause();source.Seek(12);yield return null;
            var trail=app.view.Table.Find("FK tip trail");
            var ink=trail.Find("Meta loop stroke");
            var shape=ink.GetComponent<MeshFilter>().sharedMesh; var material=ink.GetComponent<Renderer>().sharedMaterial;
            Assert.That(shape.vertexCount,Is.EqualTo(241*8));
            Assert.That(material.GetFloat("_Progress"),Is.EqualTo(1));
            var tip=trail.Find("Recorded tip cursor"); var end=tip.localPosition;
            source.Seek(0);yield return null; Assert.That(Vector3.Distance(tip.localPosition,end),Is.LessThan(.0001f));
            Assert.That(shape.bounds.size.z,Is.InRange(.20f,.212f)); Assert.That(shape.bounds.size.y,Is.InRange(.122f,.131f));
            source.Seek(2.025);yield return null;
            Assert.That(material.GetFloat("_Progress"),Is.EqualTo(2.025f/12).Within(.00001f));
            Assert.That(Vector3.Distance(tip.localPosition,end),Is.GreaterThan(.02f));
            Tap("Record tools");yield return null;Tap("Record in");
            source.Seek(8);yield return null;Tap("Record out"); Tap("Review library");yield return null;
            Tap("Review save");yield return WaitForSave();
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Review card").Label.text,Does.Contain("Demo"));
            yield return ReloadScene("Synthetic");
            Assert.That(app.Recording.SourceType,Is.EqualTo("Synthetic"));
            Assert.That(app.Recording.RangeStart,Is.EqualTo(2.025));Assert.That(app.Recording.RangeEnd,Is.EqualTo(8));
            Tap("Record tools");yield return null;Tap("Record source");yield return null;
            Assert.That(app.Recording.SourceType,Is.EqualTo("Recorded"));
        }
        [UnityTest] public IEnumerator LostHandNeverCommitsANewPointOnReacquisition()
        {
            Tap("Recorded run");yield return null;
            var at=app.view.SeekHandle.localPosition;at.x=-.05f;
            var start=app.view.Table.TransformPoint(at);
            app.OnHandInput(0,true,true,start,GripGate.Edge.Press);
            app.OnHandInput(0,false,false,default,GripGate.Edge.Cancel);
            double frozen=app.Recording.Elapsed;
            at.x=.20f;
            var other=app.view.Table.TransformPoint(at);
            app.OnHandInput(0,true,true,other,GripGate.Edge.None);
            app.OnHandInput(0,true,false,other,GripGate.Edge.Release);
            Assert.That(app.Recording.Elapsed,Is.EqualTo(frozen));Assert.That(app.Recording.Playing,Is.False);
        }
        [UnityTest]
        public IEnumerator BundledRunHandControlsSeekAndRenderedModel()
        {
            app.Activate("Edit path");
            yield return null;
            Tap("Recorded run");
            yield return null;
            Assert.That(app.Model.IsRecorded, Is.True);
            Assert.That(app.Recording.Playing, Is.False);
            Assert.That(app.view.RobotSpace.gameObject.activeSelf, Is.False);
            Assert.That(app.Recording.MappingVerified, Is.False, "This run must disclose its nominal model mapping");

            Tap("Record play");
            Assert.That(app.Recording.Playing, Is.True);
            app.Recording.Tick(.6);
            double beforeRecenter = app.Recording.Elapsed;
            Tap("Recenter");
            Assert.That(app.Model.IsRecorded && app.Recording.Playing, Is.True);
            Assert.That(app.Recording.Elapsed, Is.EqualTo(beforeRecenter));
            Tap("Record play");
            double paused = app.Recording.Elapsed;
            yield return null;
            Assert.That(app.Recording.Playing, Is.False);
            Assert.That(paused, Is.GreaterThanOrEqualTo(.6));
            Assert.That(app.Recording.Elapsed, Is.EqualTo(paused));

            Tap("Record restart");
            yield return null;
            Assert.That(app.Recording.Elapsed, Is.Zero);
            Vector3 handle = app.view.SeekHandle.position;
            Assert.That(app.view.Hit(handle), Is.EqualTo("Seek"));
            Vector3 middle = app.view.Table.Find("Recording timeline").position;
            app.OnHandInput(1, true, true, handle, GripGate.Edge.Press);
            app.OnHandInput(1, true, true, middle, GripGate.Edge.None);
            app.OnHandInput(1, true, false, middle, GripGate.Edge.Release);
            Assert.That(app.Recording.Elapsed, Is.EqualTo(app.Recording.Duration / 2).Within(.001));
            Assert.That(app.Recording.Playing, Is.False);
            double sought = app.Recording.Elapsed;
            Tap("Record back", 1);
            Assert.That(app.Recording.Elapsed, Is.EqualTo(sought - 5).Within(.001));
            Tap("Record forward", 1);
            Assert.That(app.Recording.Elapsed, Is.EqualTo(sought).Within(.001));

            app.Recording.Seek(12);
            yield return null;
            Assert.That(app.Recording.Current.MeasuredValid, Is.True);
            Assert.That(app.Recording.Current.TargetValid, Is.True);
            Transform measured = app.view.Table.Find("Recorded measured SO-101");
            Transform target = app.view.Table.Find("Recorded target skeleton");
            Assert.That(measured, Is.Not.Null);
            Assert.That(target, Is.Not.Null);
            Assert.That(measured.gameObject.activeInHierarchy, Is.True);
            Assert.That(target.gameObject.activeInHierarchy, Is.True);
            MeshFilter[] visuals = measured.GetComponentsInChildren<MeshFilter>();
            Assert.That(visuals.Length, Is.GreaterThanOrEqualTo(5));
            foreach (MeshFilter visual in visuals)
            {
                Assert.That(visual.sharedMesh, Is.Not.Null);
                Assert.That(visual.sharedMesh.vertexCount, Is.GreaterThan(0));
                Assert.That(visual.sharedMesh.bounds.size.sqrMagnitude, Is.GreaterThan(0));
            }
            Capture(app.headCamera);
        }

        [UnityTest]
        public IEnumerator RecordedLifecycleAndColdRestoreRemainPausedWithDurableCursor()
        {
            app.Activate("Recorded run"); yield return null;
            app.Recording.Seek(12);
            app.Activate("Record play"); app.Recording.Tick(1.25);
            app.SendMessage("OnApplicationPause", true);
            double cursor = app.Recording.Elapsed;
            Assert.That(app.Recording.Playing, Is.False);
            Assert.That(app.Model.Suspended, Is.True);
            app.SendMessage("OnApplicationPause", false);
            yield return null;
            Assert.That(app.Recording.Playing, Is.False);
            Assert.That(app.Recording.Elapsed, Is.EqualTo(cursor));
            yield return WaitForSave();
            SessionSnapshot saved = new SaveStore(saveDirectory).Load(out _);
            Assert.That(saved.schemaVersion, Is.EqualTo(2));
            Assert.That(saved.sourceMode, Is.EqualTo("Recorded"));
            Assert.That(saved.selectedRunId, Is.EqualTo(app.Recording.RunId));
            Assert.That(saved.recordedPlaybackSeconds, Is.EqualTo(cursor));

            yield return ReloadScene();
            Assert.That(app.Model.IsRecorded, Is.True);
            Assert.That(app.Recording.Elapsed, Is.EqualTo(cursor));
            Assert.That(app.Recording.Playing, Is.False);
            yield return null;
            Assert.That(app.Recording.Elapsed, Is.EqualTo(cursor));
        }

        [UnityTest]
        public IEnumerator SimulationDraftAndRecordedCursorSurviveSwitchesAndSimulationColdStart()
        {
            app.Activate("Edit path"); yield return null;
            Assert.That(app.Model.BeginDrag(), Is.True);
            app.Model.Move(.24); app.Model.Release();
            float deadline = Time.realtimeSinceStartup + 10;
            while (app.Model.Validation == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(app.Model.Validation.Result, Is.EqualTo(CheckResult.Pass));
            int history = app.Model.Draft.undo.Count;
            app.Activate("Recorded run"); yield return null;
            app.Recording.Seek(12);
            app.Activate("Record forward");
            double cursor = app.Recording.Elapsed;
            app.Activate("Simulation");
            yield return null;
            Assert.That(app.Model.IsSimulation, Is.True);
            Assert.That(app.Model.Draft.height, Is.EqualTo(.24));
            Assert.That(app.Model.Draft.undo.Count, Is.EqualTo(history));
            Assert.That(app.view.RobotSpace.gameObject.activeSelf, Is.True);
            yield return WaitForSave();

            yield return ReloadScene();
            Assert.That(app.Model.IsSimulation, Is.True);
            Assert.That(app.Model.Draft.height, Is.EqualTo(.24));
            Assert.That(app.Model.Draft.undo.Count, Is.EqualTo(history));
            app.Activate("Recorded run"); yield return null;
            Assert.That(app.Recording.Elapsed, Is.EqualTo(cursor));
            Assert.That(app.Recording.Playing, Is.False);
        }

        internal static void Capture(Camera camera,string filename="Editor-recorded.png")
        {
            var texture = RenderTexture.GetTemporary(1440, 1080, 24);
            RenderTexture previous = RenderTexture.active;
            RenderTexture target = camera.targetTexture;
            var image = new Texture2D(1440, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = texture; camera.Render(); RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, 1440, 1080), 0, 0); image.Apply();
                string directory=Path.Combine("Logs","captures",Application.version);
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory,filename), image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = target; RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(texture); UnityEngine.Object.Destroy(image);
            }
        }
    }
}
#endif
