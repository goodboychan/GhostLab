#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GhostLab.Tests
{
    public sealed class WorkbenchTests
    {
        string saveDirectory;
        [UnitySetUp]
        public IEnumerator Setup()
        {
            saveDirectory=Path.Combine(Path.GetTempPath(),"GhostLab-play-"+Guid.NewGuid().ToString("N"));
            GhostLabApp.StorageOverrideForTests=saveDirectory;
            GhostLabApp.StartInSimulationForTests=true;
            EditorSceneManager.LoadSceneInPlayMode("Assets/GhostLab/Scenes/GhostLabMain.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        {
            var app=UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            while(app && !app.StorageProbe.IsCompleted) yield return null;
            if(app) UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
            GhostLabApp.StorageOverrideForTests=null;
            GhostLabApp.StartInSimulationForTests=false;
            if(Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory,true);
        }
        [UnityTest]
        public IEnumerator SceneHandAdapterBoundaryAndReplayLifecycle()
        {
            var app=UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            float deadline=Time.realtimeSinceStartup+15;
            while((app.Model==null || app.Model.Validation==null) && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.That(app.Model,Is.Not.Null);
            Assert.That(app.Model.Validation.Result,Is.EqualTo(CheckResult.Blocked));
            app.Activate("Edit path");
            yield return null;
            Vector3 origin=app.view.Handle.position;
            app.OnHandInput(0,true,true,origin,GripGate.Edge.Press);
            app.OnHandInput(0,true,true,origin+app.view.Table.up*.14f,GripGate.Edge.None);
            app.OnHandInput(0,true,false,origin+app.view.Table.up*.14f,GripGate.Edge.Release);
            deadline=Time.realtimeSinceStartup+10;
            while(app.Model.Validation==null && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.That(app.Model.Draft.height,Is.EqualTo(.24).Within(.0001));
            Assert.That(app.Model.Validation.Result,Is.EqualTo(CheckResult.Pass));
            Assert.That(app.Model.Draft.undo.Count,Is.EqualTo(1));
            yield return null;
            Capture(app.headCamera,"Editor-workbench.png");
            app.Activate("Preview");
            app.Model.Tick(3);
            app.SendMessage("OnApplicationPause",true);
            Assert.That(app.Model.Draft.workState,Is.EqualTo(WorkState.Paused));
            double elapsed=app.Model.Draft.elapsed;
            app.SendMessage("OnApplicationPause",false);
            yield return null;
            Assert.That(app.Model.Draft.workState,Is.EqualTo(WorkState.Paused));
            Assert.That(app.Model.Draft.elapsed,Is.EqualTo(elapsed));
            app.Activate("Preview");
            app.Model.Tick(CompiledTrajectory.Duration);
            yield return null;
            Assert.That(app.Model.Draft.workState,Is.EqualTo(WorkState.Completed));
            app.Activate("Edit path");
            Assert.That(app.Model.Draft.elapsed,Is.Zero);
            string fingerprint=app.Model.Plan.Fingerprint;
            app.Activate("Table up"); app.Activate("Recenter");
            Assert.That(app.Model.Plan.Fingerprint,Is.EqualTo(fingerprint));
            deadline=Time.realtimeSinceStartup+5;
            while(app.SaveStatus!="Saved" && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.That(app.SaveStatus,Is.EqualTo("Saved"));
            Assert.That(new SaveStore(saveDirectory).Load(out _).taskDrafts[0].height,Is.EqualTo(.24).Within(.0001));
        }
        [UnityTest]
        public IEnumerator ActualSceneCancellationKeepsUncommittedDraft()
        {
            var app=UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            float deadline=Time.realtimeSinceStartup+15;
            while((app.Model==null || app.Model.Validation==null) && Time.realtimeSinceStartup<deadline) yield return null;
            app.Activate("Edit path"); yield return null;
            Vector3 start=app.view.Handle.position;
            app.OnHandInput(1,true,true,start,GripGate.Edge.Press);
            app.OnHandInput(1,true,true,start+Vector3.up*.12f,GripGate.Edge.None);
            app.OnHandInput(1,false,false,default,GripGate.Edge.Cancel);
            Assert.That(app.Model.Draft.height,Is.EqualTo(.22).Within(.0001));
            Assert.That(app.Model.Draft.committedHeight,Is.EqualTo(.10));
            Assert.That(app.Model.Draft.recoveredDraft,Is.True);
            Assert.That(app.Model.Dragging,Is.False);
            yield return null;
        }
        [UnityTest]
        public IEnumerator WorkbenchReturnsToCurrentSeatAndHasAnOffscreenRecoveryControl()
        {
            var app = UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            float end = Time.realtimeSinceStartup+12;
            while ((app.Model == null || app.Model.Validation == null) && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(app.Model,Is.Not.Null);
            app.Activate("Edit path");
            yield return new WaitForSecondsRealtime(1);
            string originalPlan = app.Model.Plan.Fingerprint;
            Transform head = app.headCamera.transform;
            app.view.Table.position = head.position-head.forward*3;
            end = Time.realtimeSinceStartup+4;
            while (!app.view.FindTableControl.gameObject.activeSelf && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(app.view.FindTableControl.gameObject.activeSelf,Is.True);
            Vector3 button = app.view.FindTableControl.position;
            Assert.That(app.view.Hit(button),Is.EqualTo("Find table"));
            app.OnHandInput(0,true,true,button,GripGate.Edge.Press);
            app.OnHandInput(0,true,false,button,GripGate.Edge.Release);
            Assert.That(Vector3.Dot(head.forward,app.view.Table.position-head.position),Is.GreaterThan(0));
            Assert.That(app.view.FindTableControl.gameObject.activeSelf,Is.False);
            // The table can be visible while its menu faces away from the user.
            app.view.Table.Rotate(Vector3.up,180,Space.World);
            end = Time.realtimeSinceStartup+4;
            while (!app.view.FindTableControl.gameObject.activeSelf && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(app.view.FindTableControl.gameObject.activeSelf,Is.True);
            app.SendMessage("OnApplicationPause",true);
            app.view.Table.position = head.position-head.forward*3;
            app.SendMessage("OnApplicationPause",false);
            end = Time.realtimeSinceStartup+3;
            while (Vector3.Dot(head.forward,app.view.Table.position-head.position) <= 0 && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(Vector3.Dot(head.forward,app.view.Table.position-head.position),Is.GreaterThan(0));
            Assert.That(app.Model.Plan.Fingerprint,Is.EqualTo(originalPlan));
        }
        static void Capture(Camera camera,string filename)
        {
            var texture=RenderTexture.GetTemporary(1440,1080,24);
            var previous=RenderTexture.active;
            var target=camera.targetTexture;
            var image=new Texture2D(1440,1080,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=texture; camera.Render();
                RenderTexture.active=texture;
                image.ReadPixels(new Rect(0,0,1440,1080),0,0); image.Apply();
                string directory=Path.Combine("Logs","captures",Application.version);
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory,filename),image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=target; RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(texture); UnityEngine.Object.Destroy(image);
            }
        }

        [UnityTest]
        public IEnumerator FrontMenuRecenterSnapsToHeadYawAndKeepsTheDraft()
        {
            var app = UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            float end = Time.realtimeSinceStartup+12;
            while ((app.Model == null || app.Model.Validation == null) && Time.realtimeSinceStartup<end) yield return null;
            Assert.That(app.Model,Is.Not.Null);
            var button = app.view.Buttons.Find(b => b.Id == "Recenter");
            Assert.That(button.Enabled,Is.True);
            Assert.That(app.view.Buttons.FindAll(b => b.Id == "Recenter").Count,Is.EqualTo(1));
            string plan = app.Model.Plan.Fingerprint;
            double height = app.Model.Draft.height;
            var preferences = app.Model.Snapshot.placement;
            preferences.distanceOffset = .04; preferences.heightOffset = .03; preferences.displayScale = 1.08;
            Transform head = app.headCamera.transform;
            Vector3 yaw = Quaternion.Euler(0,70,0)*Vector3.forward;
            foreach (float pitch in new[] { 36f, 90f })
            {
                head.rotation = Quaternion.Euler(pitch,70,0);
                Vector3 point = button.Surface.position;
                Assert.That(app.view.Hit(point),Is.EqualTo("Recenter"));
                app.OnHandInput(0,true,true,point,GripGate.Edge.Press);
                app.OnHandInput(0,true,false,point,GripGate.Edge.Release);
                Vector3 expected = head.position + .54f*yaw - .40f*Vector3.up;
                Assert.That(Vector3.Distance(expected,app.view.Table.position),Is.LessThan(.001f));
                Assert.That(Vector3.Angle(yaw,app.view.Table.forward),Is.LessThan(.05f));
                Assert.That(Vector3.Dot(app.view.Table.up,Vector3.up),Is.GreaterThan(.9999f));
            }
            Assert.That(app.view.Table.localScale.x,Is.EqualTo(1.08f).Within(.001f));
            Assert.That(app.Model.Plan.Fingerprint,Is.EqualTo(plan));
            Assert.That(app.Model.Draft.height,Is.EqualTo(height));
            yield return null;
            Assert.That(button.Label.text,Is.EqualTo("Centered"));
        }
    }
}
#endif
