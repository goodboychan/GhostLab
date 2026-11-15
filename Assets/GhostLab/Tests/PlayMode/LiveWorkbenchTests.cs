#if UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GhostLab.Tests
{
    public sealed class LiveWorkbenchTests
    {
        // Loopback fixture for the normal scene/socket path. These values are synthetic.
        sealed class Fixture : IDisposable
        {
            readonly UdpClient socket = new UdpClient(new IPEndPoint(IPAddress.Loopback,0));
            readonly Thread thread;
            volatile bool stopping;
            public volatile bool Withhold;
            public volatile bool Outside;
            public volatile bool Moving;
            public volatile bool SendPreviousFirst;
            public IPEndPoint Address => (IPEndPoint)socket.Client.LocalEndPoint;
            public Fixture() { thread = new Thread(Run) { IsBackground=true }; thread.Start(); }
            void Run()
            {
                var sender = new IPEndPoint(IPAddress.Any,0);
                string session = Guid.NewGuid().ToString("N");
                int sequence = 0;
                byte[] previous=null;
                try
                {
                    while (!stopping)
                    {
                        string[] query = Encoding.ASCII.GetString(socket.Receive(ref sender)).Split(' ');
                        if (Withhold || query.Length != 3 || query[0] != "OBS1") continue;
                        sequence++;
                        string n = sequence.ToString(CultureInfo.InvariantCulture);
                        string t = (.1*sequence).ToString("R",CultureInfo.InvariantCulture);
                        bool outside = Outside;
                        string quality = outside ? "\"kind\":\"measured_outside_range\",\"outsideRangeJoints\":[\"elbow_flex\"]" : "\"kind\":\"measured\"";
                        string elbow = outside ? "-1.49" : Moving ? Math.Sin(sequence*.22).ToString("R",CultureInfo.InvariantCulture) : "0";
                        string json = "{\"protocolVersion\":1,\"observerId\":\""+query[1]+"\",\"poll\":"+query[2]+
                            ","+quality+",\"valid\":true,\"robotId\":\"5AA9017076\",\"sessionId\":\""+session+
                            "\",\"sequence\":"+n+",\"clockDomain\":\"synthetic.loopback\",\"readStartMonotonicSeconds\":"+t+
                            ",\"robotMonotonicSeconds\":"+t+",\"ageSeconds\":0.01,\"qMeasRad\":[0.2,0.1,"+elbow+",-0.1,0],\"gripperPercent\":44,"+
                            "\"profileId\":\"so101-new-calib-a758567c-nominal-v1\",\"modelHash\":\"3a65d2d35e68a8d2f0c2cc176d19b884506543c93ba72980145b80abe276022c\","+
                            "\"mappingId\":\"lerobot-degrees-to-urdf-nominal-unverified-v1\",\"calibrationId\":\"c0065a1448284e2c2594438928cc150268e29b2aa5f55c3dbcd6cd18dc66b982\","+
                            "\"jointSchema\":\""+LiveMonitor.JointSchema+"\",\"mappingVerified\":false}";
                        byte[] bytes = Encoding.ASCII.GetBytes(json);
                        if(SendPreviousFirst && previous!=null)socket.Send(previous,previous.Length,sender);
                        socket.Send(bytes,bytes.Length,sender);previous=bytes;
                    }
                }
                catch (ObjectDisposedException) when (stopping) { }
                catch (SocketException) when (stopping) { }
            }
            public void Dispose() { stopping = true; socket.Close(); thread.Join(1000); }
        }

        Fixture fixture;
        TcpListener wristServer;
        GhostLabApp app;
        string directory;
        [UnitySetUp] public IEnumerator Setup()
        {
            fixture = new Fixture();
            wristServer = new TcpListener(IPAddress.Loopback,0);
            wristServer.Start();
            GhostLabApp.WristPortOverrideForTests = ((IPEndPoint)wristServer.LocalEndpoint).Port;
            GhostLabApp.LiveEndpointOverrideForTests = fixture.Address;
            directory=Path.Combine(Path.GetTempPath(),"GhostLab-live-"+Guid.NewGuid().ToString("N"));
            GhostLabApp.StorageOverrideForTests = directory;
            GhostLabApp.StartInSimulationForTests = true;
            EditorSceneManager.LoadSceneInPlayMode("Assets/GhostLab/Scenes/GhostLabMain.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            app = UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            yield return Until(() => app?.Model != null && app.Live != null);
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            while (app && !app.StorageProbe.IsCompleted) yield return null;
            if (app) UnityEngine.Object.Destroy(app.gameObject);
            yield return null;
            fixture?.Dispose();
            wristServer?.Stop(); GhostLabApp.WristPortOverrideForTests = 0;
            GhostLabApp.LiveEndpointOverrideForTests = null; GhostLabApp.StorageOverrideForTests = null;
            GhostLabApp.StartInSimulationForTests = false;
            if (Directory.Exists(directory)) Directory.Delete(directory,true);
        }
        static IEnumerator Until(Func<bool> condition)
        {
            double deadline = Time.realtimeSinceStartupAsDouble+12;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(condition(),Is.True,"Timed out waiting for the live workbench transition");
        }
        void TapButton(string id)
        {
            var b=app.view.Buttons.Find(button=>button.Id==id);
            Assert.That(b.Enabled,Is.True,id);
            Assert.That(app.view.Hit(b.Surface.position),Is.EqualTo(id));
            app.OnHandInput(0,true,true,b.Surface.position,GripGate.Edge.Press);
            app.OnHandInput(0,true,false,b.Surface.position,GripGate.Edge.Release);
        }
        [UnityTest] public IEnumerator PausedRecordingKeepsAnExplicitPartialClipAfterReopening()
        {
            fixture.Moving=true; app.Activate("Live monitor");yield return Until(()=>app.Live.Accepted>=2);
            TapButton("Live capture");long first=app.Live.Accepted;yield return Until(()=>app.Live.Accepted>=first+5);
            app.SendMessage("OnApplicationPause",true);
            var partial=new CaptureStore(directory).Load(out _);
            Assert.That(partial.partialReason,Is.EqualTo("Headset paused"));Assert.That(partial.samples.Length,Is.GreaterThan(1));
            app.SendMessage("OnApplicationPause",false);yield return null;
            app.Activate("Live recorded");yield return null;
            Assert.That(app.Recording.Title,Is.EqualTo("Partial recording"));Assert.That(app.Recording.PartialReason,Is.EqualTo("Headset paused"));
        }
        [UnityTest] public IEnumerator ADelayedPreviousPollDoesNotHideTheCurrentObservationOrInterruptCapture()
        {
            fixture.SendPreviousFirst=true;app.Activate("Live monitor");
            yield return Until(()=>app.Live.Accepted>=3);TapButton("Live capture");
            long start=app.Live.Accepted;yield return Until(()=>app.Live.Accepted>=start+8);
            TapButton("Live stop");yield return null;
            var clip=new CaptureStore(directory).Load(out _);
            Assert.That(clip,Is.Not.Null);Assert.That(clip.samples.Length,Is.GreaterThanOrEqualTo(7));
            Assert.That(clip.partialReason,Is.Not.EqualTo("Signal lost"));
        }
        [UnityTest] public IEnumerator HandCaptureReviewRangeAndColdOfflineReplay()
        {
            fixture.Moving=true;
            app.Activate("Live monitor"); yield return Until(()=>app.Live.Accepted>=2);
            TapButton("Live capture");
            long started=app.Live.Accepted;
            yield return Until(()=>app.Live.Accepted>=started+12);
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Live capture").Enabled,Is.False);
            Assert.That(app.view.Hit(app.view.Buttons.Find(b=>b.Id=="Live capture").Surface.position),Is.Not.EqualTo("Live stop"));
            TapButton("Live stop");
            Assert.That(new CaptureStore(directory).Load(out _),Is.Not.Null);
            yield return null;
            TapButton("Live recorded"); yield return null;
            Assert.That(app.Model.IsRecorded,Is.True); Assert.That(app.Recording.HasTargetChannel,Is.False);
            Assert.That(app.view.Table.Find("Recorded target skeleton").gameObject.activeSelf,Is.False);
            var tip=app.view.Table.Find("FK tip trail/Recorded tip cursor");
            Assert.That(tip.gameObject.activeInHierarchy,Is.True);
            var armTip=app.view.Table.Find("Recorded measured SO-101").GetComponentsInChildren<Transform>();
            var frame=Array.Find(armTip,x=>x.name=="gripper_frame_link");
            Assert.That(Vector3.Distance(frame.position,tip.position),Is.LessThan(.0001f));
            var first=tip.localPosition;
            Vector3 rail=app.view.SeekHandle.localPosition; rail.x=.15f;
            Vector3 timePoint=app.view.Table.TransformPoint(rail);
            app.OnHandInput(1,true,true,timePoint,GripGate.Edge.Press);
            app.OnHandInput(1,true,false,timePoint,GripGate.Edge.Release);
            yield return null;
            Assert.That(app.Recording.Elapsed,Is.GreaterThan(.3));
            Assert.That(Vector3.Distance(tip.localPosition,first),Is.GreaterThan(.001f));
            Assert.That(Vector3.Distance(frame.position,tip.position),Is.LessThan(.0001f));
            TapButton("Record tools");yield return null;
            TapButton("Record in");yield return null;
            app.Recording.Seek(app.Recording.Duration*.9);yield return null;
            TapButton("Record out");TapButton("Record speed");yield return null;
            Assert.That(app.Recording.HasRange,Is.True);Assert.That(app.Recording.Speed,Is.EqualTo(.25));
            Assert.That(app.view.Table.Find("Replay interval").gameObject.activeInHierarchy,Is.True);
            Assert.That(app.view.Table.Find("FK tip trail/Selected path span").gameObject.activeInHierarchy,Is.True);
            RecordedWorkbenchTests.Capture(app.headCamera,"Editor-clip-range-"+Application.version+".png");
            string clipId=app.Recording.RunId;
            fixture.Dispose();fixture=null;
            TapButton("Record source");yield return null;
            Assert.That(app.Recording.HasTargetChannel,Is.True);
            TapButton("Record tools");yield return null;TapButton("Record source");yield return null;
            Assert.That(app.Recording.RunId,Is.EqualTo(clipId));
            app.SendMessage("OnApplicationPause",true);
            UnityEngine.Object.Destroy(app.gameObject); yield return null;
            EditorSceneManager.LoadSceneInPlayMode("Assets/GhostLab/Scenes/GhostLabMain.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; app=UnityEngine.Object.FindFirstObjectByType<GhostLabApp>();
            yield return Until(()=>app?.Model!=null && app.Recording!=null);
            Assert.That(app.Model.IsRecorded,Is.True);
            Assert.That(app.Recording.RunId,Is.EqualTo(clipId));
            Assert.That(app.Live.Status(LiveObserverClient.Now),Is.EqualTo(LiveStatus.Disconnected));
            yield return null; TapButton("Record play"); yield return Until(()=>app.Recording.Elapsed>0);
        }
        [UnityTest] public IEnumerator WristPanelShowsFreshJpegsAndClosesWithoutLosingJoints()
        {
            var source=new Texture2D(320,200,TextureFormat.RGB24,false);
            source.Apply();
            byte[] jpeg=ImageConversion.EncodeToJPG(source);
            UnityEngine.Object.Destroy(source);
            int withhold=0;
            var peer=new Thread(() =>
            {
                try
                {
                    using var socket=wristServer.AcceptTcpClient();
                    using var stream=socket.GetStream();
                    using var input=new StreamReader(stream,Encoding.ASCII);
                    int seq=0;
                    while (input.ReadLine()=="WRIST1")
                    {
                        bool send=Volatile.Read(ref withhold)==0;
                        using var response=new MemoryStream();
                        using var output=new BinaryWriter(response);
                        output.Write(Encoding.ASCII.GetBytes("GLW1"));
                        output.Write(IPAddress.HostToNetworkOrder(send ? 0 : 4));
                        output.Write(IPAddress.HostToNetworkOrder(++seq));
                        output.Write(0);
                        output.Write(IPAddress.HostToNetworkOrder(send ? jpeg.Length : 0));
                        if (send) output.Write(jpeg);
                        stream.Write(response.GetBuffer(),0,(int)response.Length);
                    }
                }
                catch (IOException) { }
                catch (SocketException) { }
                catch (ObjectDisposedException) { }
            }) {IsBackground=true};
            peer.Start();
            app.Activate("Live monitor");
            yield return Until(() => app.Live.Accepted>=2);
            string session=app.Live.SessionId;
            var panel=app.view.Table.Find("Wrist camera panel");
            Assert.That(panel.gameObject.activeSelf,Is.False);
            var button=app.view.Buttons.Find(b=>b.Id=="Live wrist");
            app.OnHandInput(1,true,true,button.Surface.position,GripGate.Edge.Press);
            app.OnHandInput(1,true,false,button.Surface.position,GripGate.Edge.Release);
            var image=panel.Find("Wrist camera image");
            var title=panel.Find("Wrist camera status").GetComponent<TMPro.TextMeshPro>();
            yield return Until(()=>image.gameObject.activeInHierarchy);
            StringAssert.Contains("Live",title.text);
            Assert.That(image.GetComponent<Renderer>().sharedMaterial.mainTexture.width,Is.EqualTo(320));
            app.Activate("Live side");
            Assert.That(panel.localPosition.x,Is.LessThan(0));
            Volatile.Write(ref withhold,1);
            yield return Until(()=>!image.gameObject.activeSelf);
            StringAssert.Contains("No recent frame",title.text);
            Assert.That(app.Live.SessionId,Is.EqualTo(session));
            app.Activate("Live recorded");
            Assert.That(panel.gameObject.activeSelf,Is.False);
            Assert.That(peer.Join(1500),Is.True);
        }

        [UnityTest] public IEnumerator LiveRoomLeavesTheDeskVisibleAndMovesOnlyTheComparisonModel()
        {
            var table = app.view.Table;
            var slab = table.Find("Table").gameObject;
            var front = table.Find("Front edge").gameObject;
            var robot = table.Find("Recorded measured SO-101");
            var vrColor = app.headCamera.backgroundColor;
            Assert.That(slab.activeSelf,Is.True);
            app.Activate("Live monitor");
            yield return Until(() => app.Live.Accepted >= 2);
            Assert.That(slab.activeSelf || front.activeSelf,Is.False);
            Assert.That(robot.localPosition.x,Is.LessThan(0));
            string session = app.Live.SessionId;
            var orientation = robot.localRotation;
            var position = robot.localPosition;
            var button = app.view.Buttons.Find(b => b.Id == "Live side");
            Assert.That(app.view.Hit(button.Surface.position),Is.EqualTo(button.Id));
            app.OnHandInput(0,true,true,button.Surface.position,GripGate.Edge.Press);
            app.OnHandInput(0,true,false,button.Surface.position,GripGate.Edge.Release);
            Assert.That(robot.localPosition.x,Is.EqualTo(-position.x));
            Assert.That(robot.localRotation,Is.EqualTo(orientation));
            Assert.That(app.Live.SessionId,Is.EqualTo(session));
            app.Activate("Live disconnect");
            yield return null;
            Assert.That(slab.activeSelf,Is.False);
            // Standalone tests have no XR loader. Keep a readable VR fallback.
            Assert.That(app.headCamera.backgroundColor,Is.EqualTo(vrColor));
            app.Activate("Live recorded");
            yield return null;
            Assert.That(slab.activeSelf && front.activeSelf,Is.True);
            Assert.That(robot.localPosition,Is.EqualTo(new Vector3(-.22f,.082f,.12f)));
            app.Activate("Simulation");
            yield return null;
            Assert.That(button.Surface.gameObject.activeSelf,Is.False);
            Assert.That(app.headCamera.backgroundColor,Is.EqualTo(vrColor));
        }

        [UnityTest] public IEnumerator OutOfRangeElbowIsShownAndRecoversWithoutReconnecting()
        {
            app.Activate("Live monitor");
            yield return Until(() => app.Live.Accepted >= 2);
            string session = app.Live.SessionId;
            var robot = app.view.Table.Find("Recorded measured SO-101");
            var elbow = robot.Find("base_link/shoulder_link/upper_arm_link/lower_arm_link");
            var initial = elbow.localRotation;
            fixture.Outside = true;
            yield return Until(() => app.Live.Status(LiveObserverClient.Now) == LiveStatus.OutsideRange);
            Assert.That(Quaternion.Angle(initial,elbow.localRotation),Is.GreaterThan(80));
            var status = app.view.Table.Find("Validation").GetComponent<TMPro.TextMeshPro>();
            StringAssert.Contains("Outside range: Elbow",status.text);
            fixture.Outside = false;
            yield return Until(() => app.Live.Status(LiveObserverClient.Now) == LiveStatus.Live);
            Assert.That(app.Live.SessionId,Is.EqualTo(session));
            Assert.That(Quaternion.Angle(initial,elbow.localRotation),Is.LessThan(.1f));
            StringAssert.Contains("Live joints",status.text);
        }
        [UnityTest] public IEnumerator LiveViewFreezesOnLossAndRequiresReconnectAfterSuspend()
        {
            app.Activate("Live monitor");
            yield return Until(() => app.Live.Accepted >= 2);
            Assert.That(app.Model.IsLive,Is.True);
            Assert.That(app.Live.Measured[0],Is.EqualTo(.2));
            Assert.That(app.Live.GripperPercent,Is.EqualTo(44));
            Assert.That(app.view.Table.Find("Recorded measured SO-101").gameObject.activeInHierarchy,Is.True);
            var recenter = app.view.Buttons.Find(b => b.Id == "Recenter");
            Assert.That(recenter.Enabled,Is.True);
            Vector3 point = recenter.Surface.position;
            Assert.That(app.view.Hit(point),Is.EqualTo("Recenter"));
            string session = app.Live.SessionId;
            long count = app.Live.Accepted;
            app.OnHandInput(1,true,true,point,GripGate.Edge.Press);
            app.OnHandInput(1,true,false,point,GripGate.Edge.Release);
            yield return Until(() => app.Live.Accepted > count);
            Assert.That(app.Live.SessionId,Is.EqualTo(session));
            Assert.That(app.Model.IsLive,Is.True);
            fixture.Withhold = true;
            yield return Until(() => app.Live.Status(LiveObserverClient.Now) == LiveStatus.Stale);
            Assert.That(app.Live.Measured[0],Is.EqualTo(.2));
            app.SendMessage("OnApplicationPause",true);
            app.SendMessage("OnApplicationPause",false);
            yield return null;
            Assert.That(app.Live.Status(LiveObserverClient.Now),Is.EqualTo(LiveStatus.Disconnected));
            fixture.Withhold = false;
            var primary=app.view.Buttons.Find(b=>b.Id=="Live capture");
            Assert.That(primary.Enabled,Is.True);Assert.That(primary.Label.text,Is.EqualTo("Connect to record"));
            TapButton("Live capture");
            yield return Until(() => app.Live.Status(LiveObserverClient.Now) == LiveStatus.Live);
            yield return null;
            Assert.That(primary.Label.text,Is.EqualTo("Record 20s"));
            Assert.That(app.view.Buttons.Find(b=>b.Id=="Live stop").Enabled,Is.False);
            app.Activate("Live recorded");
            Assert.That(app.Model.IsRecorded,Is.True);
            Assert.That(app.Live.Status(LiveObserverClient.Now),Is.EqualTo(LiveStatus.Disconnected));
        }
    }
}
#endif
