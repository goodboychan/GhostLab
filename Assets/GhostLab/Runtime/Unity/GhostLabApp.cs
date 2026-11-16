using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR;
using Newtonsoft.Json;

namespace GhostLab
{
    public sealed class GhostLabApp : MonoBehaviour
    {
        public Camera headCamera;
        public WorkbenchView view;
        public HandInputAdapter hands;
        public Session Model { get; private set; }
        public RecordedPlayback Recording { get; private set; }
        public LiveMonitor Live { get; private set; }
        [Serializable] sealed class MonitorConfig
        { public string host, robotId; public int port, pollHz, wristPort; public double staleSeconds; }
        MonitorConfig monitorConfig;
        LiveObserverClient observer;
        LiveRoomView room;
        WristCameraPanel wristPanel;
        bool modelOnRight;
        LiveStatus? loggedStatus;
        double nextMonitorLog;
        RecordedRobotView measuredRobot, targetRobot;
        internal const string MetaLoopId="demo-meta-loop-v1";
        RecordedPlayback example, latest, metaLoop;
        ReviewStore reviewStore;
        List<SavedReview> reviews=new List<SavedReview>();
        RecordedRun latestRun, archivedRun;
        string exampleRunHash,exampleCalibration,reviewNotice="";
        int cardIndex, tagIndex;
        string pressedNoteCard,pressedEventId;
        WorkbenchView.FrontAction pressedFrontAction;
        bool pulseShown,finishReported;
        float pulseUntil;
        static int NoteIndex(string id)=>id=="Review moment 0"?0:id=="Review moment 1"?1:-1;
        bool scrubbed;
        double signalLostAt=-1;
        RecordedPlayback drawnRecording;
        RecordedPose drawnPose;
        LiveJointFrame lastAccepted;
        LiveCapture capture;
        CaptureStore clips;
        RecordedRun retryClip;
        ReviewTrail trail;
        readonly ReplayFrameTiming reviewTiming = new ReplayFrameTiming();
        string clipNotice="";
        bool returnToLive;
        float nextRecordedCheckpoint;
        SaveStore store;
        SaveQueue saves;
        Task<SessionSnapshot> loading;
        Task<ValidationReport> checking;
        CompiledTrajectory checkingPlan;
        CancellationTokenSource cancellation;
        long requestedRevision = -1, lastSaveVersion = -1;
        string requestedFingerprint, loadNotice = "";
        float nextCheck, nextCheckpoint, nextPresence, startTime;
        int owner = -1;
        string selected, hover;
        double grabOffset;
        bool appFocused = true, appPaused, present = true, loaded, autoIssue;
        bool placementPending, hadHeadTracking;
        float placeAfter;
        readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        bool xrWasRunning, loggedRenderTarget;
        string previewCardId;
        public string SaveStatus => saves?.Status ?? "Loading";
        public Task StorageProbe { get; private set; } = Task.CompletedTask;
#if UNITY_EDITOR
        public static string StorageOverrideForTests;
        public static System.Net.IPEndPoint LiveEndpointOverrideForTests;
        public static int WristPortOverrideForTests;
        // Earlier scene tests begin from the simulation bench, as the app did before 0.6.5.
        public static bool StartInSimulationForTests;
#endif
        // The lab pairing tool writes this file. Only paired headsets can reach the live observer.
        const string LabPairingFile = "motion-notes-device.json";
        string storageRoot;

        void Awake()
        {
            Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
            startTime = Time.realtimeSinceStartup;
            room = new LiveRoomView(headCamera);
            view.Construct();
            string storageDirectory = Path.Combine(Application.persistentDataPath,"GhostLab");
#if UNITY_EDITOR
            storageDirectory = StorageOverrideForTests ?? storageDirectory;
#endif
            storageRoot = storageDirectory;
            store = new SaveStore(storageDirectory);
            clips = new CaptureStore(storageDirectory);
            reviewStore = new ReviewStore(storageDirectory);
            view.Notes=new ReviewNotes(storageDirectory,this);
            saves = new SaveQueue(store);
            loading = Task.Run(() => store.Load(out loadNotice));
            hands.Input += OnHandInput;
            hands.Poke += OnPoke;
        }
        void Update()
        {
            if (!loaded)
            {
                if (!loading.IsCompleted) return;
                if (loading.IsFaulted)
                {
                    Debug.LogError("GhostLab load failed: "+loading.Exception?.GetBaseException().Message);
                    loadNotice = "Save unavailable. This draft is temporary.";
                }
                var persisted = loading.IsCompletedSuccessfully ? loading.Result : null;
                var previousState = persisted?.taskDrafts[persisted.selectedTask].workState;
                var previousPlan = persisted?.taskDrafts[persisted.selectedTask].planFingerprint;
                Model = new Session(persisted);
                if (previousState == WorkState.Completed || previousState == WorkState.Paused)
                    Debug.Log($"GhostLab draft restore task={Model.Task.Id} previous={previousState} fingerprintMatch={previousPlan == Model.Plan.Fingerprint} elapsed={Model.Draft.elapsed:F2}");
                LoadRecording();
                loaded = true; autoIssue = Model.IsSimulation && !Model.Draft.tutorialSeen;
                SubsystemManager.GetSubsystems(inputs);
                foreach (XRInputSubsystem input in inputs) input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
                view.Place(headCamera,Model.Snapshot.placement); QueuePlacement();
                // A first launch opens the bundled recording and its timestamp notes directly.
                // Returning users keep the mode they last saved.
                bool openExample = !store.HadSavedSession;
#if UNITY_EDITOR
                openExample &= !StartInSimulationForTests;
#endif
                if (openExample && view.Notes.Bundle != null) Activate("Try motion notes");
                Debug.Log("GhostLab ready in "+(Time.realtimeSinceStartup-startTime).ToString("F2")+"s. "+loadNotice);
                StorageProbe=ProbeStorage();
            }
            CheckPresence();
            if (placementPending && !Model.Suspended && Time.unscaledTime >= placeAfter && owner < 0 && !Model.Dragging)
            {
                var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                if (!head.isValid || !head.TryGetFeatureValue(CommonUsages.isTracked,out bool tracking) || tracking)
                { view.Place(headCamera,Model.Snapshot.placement); placementPending = false; }
            }
            view.UpdateFindTable(headCamera,!Model.Suspended && !Model.Dragging,selected == "Find table");
            if (Model.IsSimulation) PollValidation();
            Model.Tick(Time.unscaledDeltaTime);
            if (Model.IsRecorded && Recording != null)
            {
                bool wasPlaying = Recording.Playing;
                Recording.Tick(Time.unscaledDeltaTime);
                if (Time.unscaledTime >= nextRecordedCheckpoint || (wasPlaying && !Recording.Playing))
                { CheckpointRecording(); nextRecordedCheckpoint = Time.unscaledTime+1; }
            }
            reviewTiming.Frame(Model.IsRecorded && Recording!=null && Recording.Playing && !Model.Suspended);
            if (autoIssue && Model.Validation != null && present && appFocused)
            {
                autoIssue = false;
                if (Model.Validation.Result == CheckResult.Blocked) Model.Preview(true);
            }
            if (Model.Dragging && Time.unscaledTime >= nextCheckpoint)
            { Model.CheckpointDrag(); nextCheckpoint = Time.unscaledTime+1.0f; }
            if (Model.SaveVersion != lastSaveVersion)
            { saves.Request(Model.Snapshot); lastSaveVersion = Model.SaveVersion; }
            saves.Pump();
            room.Update(Model.IsLive && !Model.Suspended);
            if (Model.IsLive)
                PresentLive();
            else if (Model.IsRecorded && Recording != null)
            {
                UpdateMomentFocus();
                if (drawnRecording!=Recording || drawnPose==null || drawnPose.TimeSeconds!=Recording.Elapsed)
                {
                    drawnRecording=Recording; drawnPose=Recording.Current;
                    measuredRobot.Show(drawnPose.MeasuredRadians,drawnPose.MeasuredValid,drawnPose.MeasuredGripperPercent,drawnPose.GripperTicks);
                    targetRobot.Show(drawnPose.TargetRadians,drawnPose.TargetValid && view.Focus==null,drawnPose.TargetGripperPercent);
                }
                trail.Present(Recording,drawnPose);
                var card=reviews.Count>0?reviews[cardIndex]:null;
                if (view.ShelfVisible && previewCardId!=card?.id) DrawCardPose(card);
                view.UpdateRecordedPresentation(Model,Recording,drawnPose,latest!=null,Recording!=example,returnToLive,
                    card,reviews.Count,SavedReview.Tags[tagIndex],ReviewHint());
            }
            else view.UpdatePresentation(Model,saves.Status,owner>=0 && selected=="Height",hover=="Height",hands.AnyHandTracked);
        }
        void LoadRecording()
        {
            try
            {
                var asset = Resources.Load<TextAsset>("SO101/run");
                var profileAsset = Resources.Load<TextAsset>("SO101/robot-profile");
                if (!asset || !profileAsset) throw new InvalidDataException("Bundled recording or model missing");
                var run = JsonConvert.DeserializeObject<RecordedRun>(asset.text);
                exampleRunHash=run.modelHash; exampleCalibration=run.calibrationId;
                example = Recording = new RecordedPlayback(run);
                var profile = JsonConvert.DeserializeObject<RecordedRobotView.Profile>(profileAsset.text);
                if (profile.profileId != Recording.RobotProfileId || profile.mappingId != Recording.MappingId ||
                    profile.sourceUrdfSha256 != run.modelHash || profile.mappingVerified != Recording.MappingVerified)
                    throw new InvalidDataException("Recording model or mapping identity mismatch");
                measuredRobot = new RecordedRobotView(view,profile,view.PartMaterial(new Color(.88f,.86f,.77f),.34f),false);
                // The logged target is unverified, so it stays a thin, muted amber reference.
                targetRobot = new RecordedRobotView(view,profile,view.MakeMaterial(new Color(.78f,.62f,.42f)),true);
                trail=new ReviewTrail(view,measuredRobot);
                view.RecordedAvailable = true;
                try
                {
                    var local=clips.Load(out clipNotice);
                    if (local!=null && local.robotProfileId==run.robotProfileId && local.modelHash==run.modelHash &&
                        local.calibrationId==run.calibrationId && local.mappingId==run.mappingId)
                    { latestRun=local; latest=new RecordedPlayback(local); }
                }
                catch (Exception e) {clipNotice="Saved clip unavailable"; Debug.LogWarning("GhostLab clip load: "+e.Message);}
                try
                {
                    reviews=reviewStore.List(out reviewNotice);
                    view.Notes.Bundle=BundledMotionReview.Load(example);
                    if(view.Notes.Bundle!=null)reviews.Add(view.Notes.Bundle.card);
                    string id=Model.Snapshot.selectedRunId;
                    if (id!=null && id!=example.RunId) Recording=PlaybackFor(id);
                    int selected=reviews.FindIndex(r=>r.id==Model.Snapshot.selectedReviewId && r.runId==Recording.RunId);
                    if(selected>=0) {cardIndex=selected; reviews[selected].Restore(Recording); tagIndex=Array.IndexOf(SavedReview.Tags,reviews[selected].tag);}
                }
                catch(Exception e) {Recording=example; reviewNotice="Saved source unavailable"; Debug.LogWarning("GhostLab review restore: "+e.Message);}
                view.HasLocalClip=latest!=null;
                if (Model.Snapshot.selectedRunId == Recording.RunId) Recording.Seek(Model.Snapshot.recordedPlaybackSeconds);
                if (Model.IsRecorded)
                {
                    Model.SelectRecordedRun(Recording.RunId);
                    view.SetRecordedMode(true);
                    PlaceReplayRobot();
                }
                Debug.Log("GhostLab recorded run loaded: "+Recording.RunId+" duration="+Recording.Duration+"; nominal model mapping unverified");
                ConfigureLive(run);
            }
            catch (Exception error)
            {
                measuredRobot?.Dispose(); targetRobot?.Dispose(); measuredRobot = targetRobot = null;
                Recording = null; view.RecordedAvailable = false;
                if (Model.IsRecorded) Model.ShowSimulation();
                Debug.LogWarning("GhostLab recording unavailable: "+error.Message);
            }
        }
        RecordedPlayback PlaybackFor(string id)
        {
            if (id==example.RunId) return example;
            if (id==MetaLoopId) return LoadMetaLoop();
            if (id==latest?.RunId) return latest;
            if (archivedRun?.runId==id && Recording?.RunId==id) return Recording;
            var pinned=LoadPinned(id);
            archivedRun=pinned;
            return new RecordedPlayback(pinned);
        }
        RecordedPlayback LoadMetaLoop()
        {
            if (metaLoop!=null) return metaLoop;
            var asset=Resources.Load<TextAsset>("SO101/meta-loop");
            if(!asset) throw new InvalidDataException("Missing Meta loop demo");
            var source=JsonConvert.DeserializeObject<RecordedRun>(asset.text);
            if(source.runId!=MetaLoopId || source.sourceType!="Synthetic" || source.mappingVerified ||
                source.modelHash!=exampleRunHash || source.robotProfileId!=example.RobotProfileId ||
                source.mappingId!=example.MappingId || source.calibrationId!=exampleCalibration)
                throw new InvalidDataException("Demo profile mismatch");
            var player=new RecordedPlayback(source);
            if(player.Count<3 || player.Duration<=0) throw new InvalidDataException("Incomplete demo");
            for(int i=0;i<player.Count;i++)
                if(!player.EvaluateAt(player.SampleTime(i)).MeasuredValid || (i>0 && player.StartsNewSpan(i)))
                    throw new InvalidDataException("Demo path contains a gap");
            metaLoop=player;
            return metaLoop;
        }
        void DrawMetaLoop()
        {
            try
            {
                var demo=LoadMetaLoop();
                OpenReview(demo); demo.ClearRange();
                if(demo.Speed!=1) demo.ToggleSpeed();
                demo.Restart(); demo.Play(); Model.SelectReview(null); CheckpointRecording();
                Debug.Log("GhostLab virtual Meta loop started");
            }
            catch(Exception e) {reviewNotice="Demo unavailable"; Debug.LogWarning("GhostLab loop: "+e.Message);}
        }
        void PlaceReplayRobot()
        {
            bool demo=Recording.RunId==MetaLoopId;
            measuredRobot.PlaceRecording(Recording.HasTargetChannel,demo);
            view.SetRecordedFootprints(Recording.HasTargetChannel,demo,view.Focus!=null);
        }
        void ClearMomentFocus()
        {
            if(view.Focus==null)return;
            Recording?.DismissMoment();view.FocusedNote=null;
            measuredRobot.ClearEmphasis();drawnRecording=null;
            view.SetRecordedFootprints(Recording.HasTargetChannel,Recording.RunId==MetaLoopId);
        }
        void UpdateMomentFocus()
        {
            if(view.Focus==null)return;
            if(Recording.Moment==RecordedPlayback.MomentPhase.None){ClearMomentFocus();return;}
            if(Recording.CrossedMoment && !pulseShown)
            {
                pulseShown=true;pulseUntil=Time.unscaledTime+.48f;
                Debug.Log($"GhostLab note pulse joint={view.Focus.joint} anchor={view.Focus.time:F5} cursor={Recording.Elapsed:F5}");
            }
            measuredRobot.SetEmphasisStrength(pulseShown && Time.unscaledTime<pulseUntil);
            if(Recording.Moment==RecordedPlayback.MomentPhase.Finished && !finishReported)
            {
                finishReported=true;
                Debug.Log($"GhostLab note replay finished joint={view.Focus.joint} anchor={view.Focus.time:F5} stopped={Recording.Elapsed:F5}");
            }
        }
        RecordedRun LoadPinned(string id)
        {
            var pinned=reviewStore.LoadClip(id);
            if (pinned.robotProfileId!=example.RobotProfileId || pinned.mappingId!=example.MappingId ||
                pinned.modelHash!=exampleRunHash || pinned.calibrationId!=exampleCalibration)
                throw new InvalidDataException("Review profile mismatch");
            return pinned;
        }
        void DrawCardPose(SavedReview card)
        {
            previewCardId=card?.id;
            Vector3[] points=null;
            RecordedPlayback source=null;
            if(card!=null)
            {
                try
                {
                    source=card.runId==Recording.RunId?Recording:card.runId==MetaLoopId?LoadMetaLoop():card.runId==example.RunId?example:
                        card.runId==latest?.RunId?latest:new RecordedPlayback(LoadPinned(card.runId));
                    var pose=source.EvaluateAt(card.cursor);
                    if(pose.MeasuredValid) points=measuredRobot.PoseOutline(pose.MeasuredRadians);
                }
                catch(Exception e){ Debug.LogWarning("GhostLab review thumbnail: "+e.Message); }
            }
            view.ShowCardPose(points);
            view.Notes.Select(card,source);
        }
        string ReviewHint()
        {
            if (!string.IsNullOrEmpty(reviewNotice)) return reviewNotice;
            if (Recording.RunId==MetaLoopId && !Recording.HasRange) return "Blue stroke follows the simulated tip";
            if (reviews.Count>(view.Notes.Bundle==null?0:1)) return "";
            if (!scrubbed && !Recording.HasRange) return "Pinch the white marker to scrub";
            if (!Recording.HasRange) return "Review tools: set a start and end";
            if (Recording.Speed==1) return "Choose Speed for quarter-speed playback";
            return "Saved reviews: choose a tag and save";
        }
        void SaveReview(SavedMoment moment=null)
        {
            try
            {
                var original=Recording==latest?latestRun:archivedRun;
                var card=reviewStore.Save(Recording,original,Recording==metaLoop?MetaLoopId:example.RunId,SavedReview.Tags[tagIndex],moment);
                cardIndex=reviews.FindIndex(existing=>existing.id==card.id);
                if(cardIndex<0){reviews.Insert(0,card);cardIndex=0;}
                if(moment!=null)
                {
                    ClearMomentFocus();card.ApplySelection(Recording);
                    previewCardId=null;view.ToggleShelf();
                }
                Model.SelectReview(card.id); CheckpointRecording();
                reviewNotice=moment!=null?"Moment saved":"Review saved  ·  "+card.tag;
                view.SavedSound();
                view.ReviewSaved(card.id,moment!=null);
                Debug.Log($"GhostLab review saved {card.id} source={card.runId} start={card.start:F2} end={card.end:F2} cursor={card.cursor:F2} speed={card.speed}");
                if(moment!=null)Debug.Log($"GhostLab moment saved card={card.id} parent={moment.parentId} joint={moment.fact.joint} anchor={moment.fact.time:F5} range={card.start:F5}..{card.end:F5}");
            }
            catch(Exception e) {reviewNotice=moment==null?"Could not save review":"Could not save moment"; Debug.LogWarning("GhostLab review save: "+e.Message);}
        }
        void OpenCard(int moment=-1)
        {
            if (reviews.Count==0) return;
            try
            {
                var card=reviews[cardIndex];
                if(moment>=0 && (view.Notes.CardId!=card.id || moment>=view.Notes.Count))return;
                var selectedNote=moment>=0?view.Notes.Snapshot(card,moment):card.moment;
                var player=PlaybackFor(card.runId);
                OpenReview(player); card.Restore(player);
                string notice="Opened review  ·  "+card.tag;
                if(selectedNote!=null)
                {
                    var fact=selectedNote.fact;
                    double destination=fact.time;
                    if(!player.SelectMoment(destination))return;
                    view.FocusedNote=selectedNote;pulseShown=false;finishReported=false;
                    measuredRobot.Emphasize(fact.joint);
                    view.SetRecordedFootprints(player.HasTargetChannel,player.RunId==MetaLoopId,true);
                    notice="";
                    Debug.Log($"GhostLab note jump card={card.id} source={card.runId} time={destination:F5} joint={fact.joint}");
                }
                Model.SelectReview(card.id); CheckpointRecording();
                tagIndex=Array.IndexOf(SavedReview.Tags,card.tag); reviewNotice=notice;
                if(moment<0 && view.ReviewOpened(card.id))Model.CompleteReviewGuide();
                Debug.Log($"GhostLab review opened {card.id} source={card.runId} start={card.start:F2} end={card.end:F2} cursor={card.cursor:F2} speed={card.speed}");
            }
            catch(Exception e){reviewNotice="Original review unavailable";Debug.LogWarning("GhostLab review open: "+e.Message);}
        }
        void ConfigureLive(RecordedRun run)
        {
            try
            {
                var config = Resources.Load<TextAsset>("SO101/live-host");
                monitorConfig = JsonConvert.DeserializeObject<MonitorConfig>(config.text);
#if UNITY_EDITOR
                if (LiveEndpointOverrideForTests != null)
                {
                    monitorConfig.host = LiveEndpointOverrideForTests.Address.ToString();
                    monitorConfig.port = LiveEndpointOverrideForTests.Port;
                }
                if (WristPortOverrideForTests>0) monitorConfig.wristPort=WristPortOverrideForTests;
#endif
                if (!System.Net.IPAddress.TryParse(monitorConfig.host,out var host) || monitorConfig.port < 1 ||
                    monitorConfig.port > 65535 || monitorConfig.pollHz < 1 || monitorConfig.pollHz > 20 ||
                    string.IsNullOrWhiteSpace(monitorConfig.robotId)) throw new InvalidDataException("Invalid GX10 observer configuration");
                Live = new LiveMonitor(monitorConfig.robotId,run.robotProfileId,run.modelHash,run.mappingId,
                    run.calibrationId,monitorConfig.staleSeconds);
                bool paired = File.Exists(Path.Combine(storageRoot,LabPairingFile));
#if UNITY_EDITOR
                paired |= LiveEndpointOverrideForTests != null;
#endif
                view.LiveAvailable = paired;
                if (monitorConfig.wristPort>0 && monitorConfig.wristPort<=65535)
                    wristPanel=new WristCameraPanel(view,host,monitorConfig.wristPort);
            }
            catch (Exception error) { Debug.LogWarning("GhostLab live monitor unavailable: "+error.Message); }
        }
        void ConnectLive()
        {
            DisconnectLive();
            observer = new LiveObserverClient(monitorConfig.host,monitorConfig.port,monitorConfig.pollHz);
            Live.Begin(observer.Id);
            loggedStatus = null; nextMonitorLog = 0;
            measuredRobot.Show(null,false);
        }
        void DisconnectLive(string reason="Observation ended")
        {
            FinishCapture(reason);
            observer?.Dispose(); observer = null;
            Live?.Disconnect();
            lastAccepted=null;
        }
        void PresentLive()
        {
            var reply = observer?.TakeLatest();
            double now = LiveObserverClient.Now;
            if (reply != null && Live.Receive(reply.Frame,reply.Poll,reply.ReceivedAt,reply.RoundTrip,now))
            {
                measuredRobot.Show(Live.Measured,true,reply.Frame.gripperPercent,reply.Frame.gripperTicks);
                lastAccepted=reply.Frame;
                capture?.Append(lastAccepted);
            }
            LiveStatus state = Live.Status(now);
            if (capture!=null)
            {
                bool receiving=state==LiveStatus.Live || state==LiveStatus.OutsideRange;
                if (receiving) signalLostAt=-1;
                else { capture.MarkGap(); if (signalLostAt<0) signalLostAt=now; }
                if (capture.SessionChanged) FinishCapture("Source changed");
                else if (!receiving && (now-signalLostAt>=1.5 || capture.TimeUsed(now)>=LiveCapture.Limit)) FinishCapture("Signal lost");
                else if (capture.Finished || capture.TimeUsed(now)>=LiveCapture.Limit) FinishCapture("Capture ended");
            }
            if (state != loggedStatus || (state == LiveStatus.Live || state == LiveStatus.OutsideRange) && now >= nextMonitorLog)
            {
                Debug.Log($"GhostLab live {state} session={Live.SessionId} seq={Live.Sequence} accepted={Live.Accepted} skipped={Live.SkippedSequences} grip={Live.GripperPercent:F1} range={Live.RangeLabel}");
                loggedStatus = state; nextMonitorLog = now+10;
            }
            wristPanel?.Update();
            view.UpdateLivePresentation(Model,Live,state,saves.Status,room.Status,wristPanel!=null,wristPanel?.IsOpen==true,
                capture,clipNotice,latest!=null,retryClip!=null);
        }
        void StartCapture()
        {
            if (capture!=null) return;
            if (retryClip!=null) { SaveCapture(retryClip); return; }
            double now=LiveObserverClient.Now;
            LiveStatus state=Live.Status(now);
            if(state==LiveStatus.Disconnected || state==LiveStatus.Stale || state==LiveStatus.Unavailable)
            { ConnectLive(); return; }
            if (lastAccepted==null || (state!=LiveStatus.Live && state!=LiveStatus.OutsideRange)) return;
            capture=new LiveCapture(lastAccepted,now,DateTime.UtcNow);
            signalLostAt=-1;
            clipNotice="";
            Debug.Log("GhostLab clip recording session="+lastAccepted.sessionId+" first="+lastAccepted.sequence);
        }
        void FinishCapture(string reason)
        {
            if (capture==null) return;
            var clip=capture.Finish(); capture=null;
            if (clip==null) {clipNotice="Too few samples to save"; return;}
            if (reason!="Capture ended" && reason!="Stopped")
            { clip.partialReason=reason; clip.title="Partial recording"; }
            SaveCapture(clip);
            Debug.Log("GhostLab clip stop "+reason);
        }
        void SaveCapture(RecordedRun clip)
        {
            try
            {
                clips.Save(clip);
                latestRun=clip; latest=new RecordedPlayback(clip); retryClip=null; view.HasLocalClip=true;
                clipNotice=clip.partialReason==null?$"Saved clip  /  {clip.durationSeconds:0.0}s":
                    $"Partial clip saved  ·  {clip.partialReason}  ·  {clip.durationSeconds:0.0}s";
                Debug.Log($"GhostLab clip saved id={clip.runId} samples={clip.samples.Length} seconds={clip.durationSeconds:F2}");
            }
            catch (Exception e)
            {
                retryClip=clip; clipNotice="Clip save failed  /  Retry save";
                Debug.LogWarning("GhostLab clip save: "+e.Message);
            }
        }
        void OpenReview(RecordedPlayback playback)
        {
            if (playback==null) return;
            ClearMomentFocus();
            reviewNotice=""; scrubbed=false;
            if (!Model.IsRecorded) returnToLive=Model.IsLive;
            wristPanel?.Close(); DisconnectLive(); CancelInput(); cancellation?.Cancel(); checking=null;
            bool changed=Recording!=playback;
            CheckpointRecording(); Recording?.Pause(); Recording=playback;
            drawnRecording=null;
            if (changed) Recording.Seek(0);
            Model.SelectRecordedRun(Recording.RunId); CheckpointRecording();
            view.SetRecordedMode(true); PlaceReplayRobot();
            Debug.Log($"GhostLab replay opened {Recording.RunId} measuredOnly={!Recording.HasTargetChannel}");
        }
        void CheckpointRecording()
        { if (Recording != null && Model.IsRecorded) Model.SetRecordedPlaybackPosition(Recording.Elapsed); }
        async Task ProbeStorage()
        {
            try
            {
                string path = Path.Combine(Path.GetDirectoryName(store.CurrentPath),"StorageProbe");
                string buildVersion = Application.version;
                string method = await Task.Run(() =>
                {
                    string marker=Path.Combine(path,"passed-"+buildVersion+".txt");
                    if(File.Exists(marker)) return File.ReadAllText(marker)+" (cached previous probe)";
                    var probe = new SaveStore(path);
                    var snapshot = new SessionSnapshot();
                    probe.Write(SaveStore.Encode(snapshot));
                    snapshot.taskDrafts[0].height = snapshot.taskDrafts[0].committedHeight = .22;
                    probe.Write(SaveStore.Encode(snapshot));
                    File.WriteAllText(probe.CurrentPath,"{broken");
                    SessionSnapshot recovered = probe.Load(out string notice);
                    if (Math.Abs(recovered.taskDrafts[0].height-.10) > 1e-8 || !notice.Contains("Recovered"))
                        throw new InvalidDataException("Backup recovery probe failed");
                    File.WriteAllText(marker,probe.WriteMethod);
                    return probe.WriteMethod;
                });
                Debug.Log("GhostLab Android-compatible storage probe PASS: "+method);
            }
            catch (Exception e) { Debug.LogError("GhostLab storage probe FAILED: "+e.Message); }
        }
        void PollValidation()
        {
            if (checking != null && checking.IsCompleted)
            {
                if (checking.IsCompletedSuccessfully && Model.AcceptValidation(checkingPlan,checking.Result))
                    Debug.Log("GhostLab validation "+checking.Result.Result+" revision "+checking.Result.Revision+
                        " evaluations "+checking.Result.Evaluations);
                checking = null;
            }
            CompiledTrajectory plan = Model.Plan;
            if (requestedRevision == plan.Revision && requestedFingerprint == plan.Fingerprint &&
                (Model.Validation != null || checking != null)) return;
            if (Time.unscaledTime < nextCheck) return;
            cancellation?.Cancel(); cancellation?.Dispose();
            cancellation = new CancellationTokenSource();
            requestedRevision = plan.Revision; requestedFingerprint = plan.Fingerprint;
            checkingPlan = plan;
            CancellationToken token = cancellation.Token;
            checking = Task.Run(() => new TrajectoryValidator(plan,token).Run(),token);
            nextCheck = Time.unscaledTime+.12f;
            view.UpdatePath(plan);
        }
        // Direct press with the index fingertip. A press counts only when the fingertip first hovers in
        // front of a button and then pushes PokePress past its face, so a finger that slides in from the
        // side or from behind never presses. The fingertip must back out before the next press. Pinch keeps
        // priority: no press starts while that hand is pinching or while any hand owns a pinch selection.
        // Set false to ship pinch-only input; finger presses are then ignored entirely.
        internal const bool PokeEnabled = true;
        const float PokePress = .008f, PokeRelease = -.008f, PokeMargin = .01f, PinchQuietAfterPoke = .5f;
        readonly bool[] pinching = new bool[2], pokeArmed = new bool[2], pokeDown = new bool[2];
        readonly bool[] pokeNeedsWithdrawal = new bool[2];
        readonly string[] pokeTarget = new string[2];
        readonly float[] pokeDeepest = new float[2], pokeQuietUntil = new float[2];
        // ready: tracked in a pointing pose (see HandInputAdapter). An open hand reaching to pinch is not ready.
        public void OnPoke(int hand, bool ready, Vector3 fingertip)
        {
            if (hand < 0 || hand > 1) return;
            if (!PokeEnabled || !loaded || Model.Suspended)
            { view.TrackPoke(hand,false,null,false); return; }
            bool allowed = ready && owner < 0 && !pinching[hand] && !pokeDown[1-hand];
            try
            {
                float depth = float.NegativeInfinity;
                if (pokeDown[hand])
                {
                    if (allowed && view.PokeDepth(pokeTarget[hand],fingertip,PokeMargin,out depth) && depth >= PokeRelease) return;
                    pokeDown[hand] = false; pokeArmed[hand] = false; pokeTarget[hand] = null;
                    pokeQuietUntil[hand] = Time.unscaledTime+PinchQuietAfterPoke;
                    if (owner < 0) view.EndSelection(true);
                    // Back out clearly before another push; noise at the face must not repeat an action.
                }
                if (allowed && pokeArmed[hand] && view.PokeDepth(pokeTarget[hand],fingertip,PokeMargin,out depth))
                {
                    pokeDeepest[hand] = Mathf.Max(pokeDeepest[hand],depth);
                    if (depth >= PokePress)
                    {
                        string target = pokeTarget[hand];
                        pokeArmed[hand] = false; pokeDown[hand] = true;
                        pokeNeedsWithdrawal[hand] = true;
                        pokeQuietUntil[hand] = Time.unscaledTime+PinchQuietAfterPoke;
                        Debug.Log($"GhostLab poke {target} by hand {hand} depth={depth:F3}");
                        view.BeginSelection(target);
                        Activate(target);
                        return;
                    }
                    if (depth < 0)
                    {
                        string nearer = view.PokeTarget(fingertip,out float nearerDepth);
                        if (nearer != null && nearer != pokeTarget[hand] && nearerDepth > depth)
                        { pokeTarget[hand] = nearer; pokeDeepest[hand] = nearerDepth; }
                    }
                    return;
                }
                if (pokeArmed[hand])
                {
                    string reason=!ready?"pose or tracking":owner>=0 || pinching[hand]?"pinch":!allowed?"other press":"left button";
                    Debug.Log($"GhostLab poke cancelled {pokeTarget[hand]} hand={hand} reason={reason} deepest={pokeDeepest[hand]:F3}");
                }
                pokeArmed[hand] = false; pokeTarget[hand] = null;
                string front = allowed ? view.PokeTarget(fingertip,out depth) : null;
                if (front == null) return;
                // Even if tracking or the button disappears, a completed touch cannot become a
                // second press until a newly tracked fingertip is clearly in front of a button.
                if (pokeNeedsWithdrawal[hand] && depth > PokeRelease) return;
                pokeNeedsWithdrawal[hand] = false;
                pokeArmed[hand] = true; pokeTarget[hand] = front; pokeDeepest[hand] = depth;
                Debug.Log($"GhostLab poke ready {front} hand={hand} depth={depth:F3}");
            }
            finally
            {
                view.TrackPoke(hand,allowed,pokeTarget[hand],pokeDown[hand]);
            }
        }
        public void OnHandInput(int hand, bool valid, bool pinched, Vector3 world, GripGate.Edge edge)
        {
            if (hand >= 0 && hand < 2) pinching[hand] = valid && pinched;
            if (!loaded || Model.Suspended) return;
            string hit=valid?view.Hit(world):null;
            view.TrackPointer(hand,hit,valid && pinched,owner);
            hover=view.HoverTarget;
            if (!valid && owner == hand) { CancelInput(); return; }
            if (owner >= 0 && owner != hand) return;
            if (owner == hand)
            {
                if (selected == "Height" && valid && pinched)
                {
                    Vector3 local = view.RobotSpace.InverseTransformPoint(world);
                    Model.Move(local.y+grabOffset);
                }
                if (selected == "Seek" && valid && pinched)
                    Recording.Seek(view.SeekFraction(world)*Recording.Duration+grabOffset);
                if (edge == GripGate.Edge.Release)
                {
                    string action = selected; owner = -1; selected = null;
                    int note=NoteIndex(action);
                    bool unchanged=note<0 || (pressedNoteCard==view.Notes.CardId && note<view.Notes.Count && pressedEventId==view.Notes.FactAt(note).id);
                    if(action=="Record play")unchanged &= Model.IsRecorded && pressedFrontAction==view.ActionAtFront(Recording);
                    view.EndSelection(action=="Height" || action=="Seek" || (hit==action && unchanged));
                    if (action == "Height")
                    { Model.Release(); Debug.Log("GhostLab height committed "+Model.Draft.height.ToString("F4")+" by hand "+hand); }
                    else if (action == "Seek")
                    { scrubbed=true; reviewNotice=""; CheckpointRecording(); Debug.Log($"GhostLab replay seek {Recording.Elapsed:F2}s id={Recording.RunId}"); }
                    else if (hit == action && unchanged) Activate(action);
                }
                return;
            }
            if (edge != GripGate.Edge.Press || hit == null) return;
            // A finger press already handled this touch. Do not let the same hand activate again by pinch.
            if (hand >= 0 && hand < 2 && (pokeDown[hand] || Time.unscaledTime < pokeQuietUntil[hand]))
            { Debug.Log("GhostLab pinch ignored after poke by hand "+hand+" on "+hit); return; }
            if(hit=="Record play")pressedFrontAction=view.ActionAtFront(Recording);
            int index=NoteIndex(hit);
            if(index>=0)
            {
                if(index>=view.Notes.Count)return;
                pressedNoteCard=view.Notes.CardId;pressedEventId=view.Notes.FactAt(index).id;
            }
            if (hit == "Height")
            {
                if (!Model.BeginDrag()) return;
                grabOffset = Model.Draft.height-view.RobotSpace.InverseTransformPoint(world).y;
                nextCheckpoint = Time.unscaledTime+1;
            }
            if (hit == "Seek")
            {
                Recording.Pause();
                double t=view.SeekFraction(world)*Recording.Duration;
                grabOffset=view.OnSeekHandle(world)?Recording.Elapsed-t:0;
                Recording.Seek(t+grabOffset);
            }
            owner = hand; selected = hit;view.TrackPointer(hand,hit,true,owner);
            view.BeginSelection(selected);
            Debug.Log("GhostLab selected "+selected+" by hand "+hand);
        }
        public void Activate(string action)
        {
            if (!loaded || Model.Suspended) return;
            Debug.Log("GhostLab action "+action);
            if (action == "Recenter" || action == "Find table")
            {
                CancelInput();
                placementPending = false;
                Model.PlacementChanged();
                view.Recenter(headCamera,Model.Snapshot.placement);
                return;
            }
            autoIssue = false;
            switch(action)
            {
                case "Live monitor":
                case "Record live":
                    if (Live == null) break;
                    CancelInput(); cancellation?.Cancel(); checking = null;
                    ClearMomentFocus();Recording.Pause(); CheckpointRecording(); Model.ObserveLive();
                    trail.Hide(); targetRobot.Root.gameObject.SetActive(false);
                    measuredRobot.PlaceForReview(true,modelOnRight);
                    view.SetLiveMode(); ConnectLive(); break;
                case "Live side":
                    if (!Model.IsLive) break;
                    modelOnRight = !modelOnRight;
                    measuredRobot.PlaceForReview(true,modelOnRight);
                    wristPanel?.SetSide(modelOnRight);
                    break;
                case "Live wrist":
                    if (!Model.IsLive || wristPanel==null) break;
                    if (wristPanel.IsOpen) wristPanel.Close();
                    else { wristPanel.SetSide(modelOnRight); wristPanel.Open(); }
                    break;
                case "Live reconnect": if (Model.IsLive) ConnectLive(); break;
                case "Live capture": if (Model.IsLive) StartCapture(); break;
                case "Live stop": if (Model.IsLive) FinishCapture("Stopped"); break;
                case "Live details": view.ToggleJointDetails(); break;
                case "Live disconnect": if (Model.IsLive) DisconnectLive(); break;
                case "Live adjust": if (Model.IsLive) { CancelInput(); view.ToggleAdjust(true); } break;
                case "Live recorded":
                case "Recorded run":
                    FinishCapture("Opened replay");
                    if (Model.IsLive && retryClip!=null) break;
                    OpenReview(latest??example); break;
                case "Meta loop":
                case "Record loop":
                    if (!Model.IsLive && !Model.Suspended) DrawMetaLoop(); break;
                case "Record source":
                    if (Model.IsRecorded && (latest!=null || Recording==metaLoop)) OpenReview(Recording==example?latest:example); break;
                case "Record tools": ClearMomentFocus();view.ToggleReviewTools(); break;
                case "Record more": if (Model.IsRecorded) view.ToggleExtras(); break;
                case "Record in": if (Model.IsRecorded && Recording.MarkStart()) {Model.SelectReview(null);reviewNotice="";} break;
                case "Record out": if (Model.IsRecorded && Recording.MarkEnd()) {Model.SelectReview(null);reviewNotice="";} break;
                case "Record full": if (Model.IsRecorded) {Recording.ClearRange();Model.SelectReview(null);reviewNotice="";} break;
                case "Record speed": if (Model.IsRecorded) {Recording.ToggleSpeed();Model.SelectReview(null);reviewNotice="";} break;
                case "Review library": if(Model.IsRecorded){ClearMomentFocus();reviewNotice="";view.ToggleShelf();} break;
                case "Review tag": if(Model.IsRecorded) {tagIndex=(tagIndex+1)%SavedReview.Tags.Length;reviewNotice="";} break;
                case "Review save": if(Model.IsRecorded && Recording.HasRange) SaveReview(); break;
                case "Review next": if(Model.IsRecorded && reviews.Count>0) {cardIndex=(cardIndex+1)%reviews.Count;reviewNotice="";} break;
                case "Try motion notes":
                case "Record notes demo":
                    if(view.Notes.Bundle!=null && !Model.IsLive && !Model.Suspended)
                    {
                        cardIndex=reviews.FindIndex(r=>r.id==BundledMotionReview.Id);
                        OpenCard();view.ToggleShelf();reviewNotice="";
                        if(!Model.Snapshot.reviewGuideCompleted)view.BeginReviewGuide(Recording.RunId);
                    }
                    break;
                case "Review card": if(Model.IsRecorded) OpenCard(); break;
                case "Review moment 0": if(Model.IsRecorded && view.ShelfVisible)OpenCard(0);break;
                case "Review moment 1": if(Model.IsRecorded && view.ShelfVisible)OpenCard(1);break;
                case "Review retry": if(Model.IsRecorded && view.ShelfVisible)view.Notes.RequestNotes();break;
                case "Record range play":
                    if(Model.IsRecorded && view.Focus!=null){ClearMomentFocus();Recording.Play();CheckpointRecording();}
                    break;
                case "Record details": view.ToggleJointDetails(); break;
                case "Live simulation":
                case "Simulation":
                    ClearMomentFocus();
                    trail?.Hide();
                    wristPanel?.Close();
                    DisconnectLive();
                    CancelInput(); CheckpointRecording(); Recording?.Pause(); Model.ShowSimulation(); view.SetRecordedMode(false);
                    measuredRobot?.Root.gameObject.SetActive(false); targetRobot?.Root.gameObject.SetActive(false); break;
                case "Record play":
                    if (!Model.IsRecorded || Recording==null || view.ShelfVisible)break;
                    var front=view.ActionAtFront(Recording);
                    Debug.Log("GhostLab front action "+front);
                    switch(front)
                    {
                        case WorkbenchView.FrontAction.ReplayMoment:
                            if(!Recording.PlayMoment(view.Focus.time))break;
                            pulseShown=false;finishReported=false;measuredRobot.SetEmphasisStrength(false);
                            reviewNotice="";
                            Debug.Log($"GhostLab note replay start joint={view.Focus.joint} anchor={view.Focus.time:F5} cursor={Recording.Elapsed:F5}");
                            break;
                        case WorkbenchView.FrontAction.SaveMoment: SaveReview(view.FocusedNote);break;
                        case WorkbenchView.FrontAction.Pause: Recording.Pause();break;
                        case WorkbenchView.FrontAction.PlayRange: Recording.Play();break;
                    }
                    CheckpointRecording();break;
                case "Record back": if (Model.IsRecorded) { Recording.Seek(Recording.Elapsed-5); CheckpointRecording(); } break;
                case "Record forward": if (Model.IsRecorded) { Recording.Seek(Recording.Elapsed+5); CheckpointRecording(); } break;
                case "Record restart": if (Model.IsRecorded) { Recording.Restart(); CheckpointRecording(); } break;
                case "Record adjust": ClearMomentFocus();CancelInput(); view.ToggleAdjust(true); break;
                case "Preview":
                    if (Model.Draft.workState == WorkState.Previewing || Model.Draft.workState == WorkState.Paused)
                        Model.PauseOrContinue();
                    else Model.Preview(Model.Validation?.Result == CheckResult.Blocked);
                    break;
                case "Edit path": Model.Edit(); break;
                case "Undo": Model.Undo(); break;
                case "Reset path": Model.Reset(); break;
                case "Try another": CancelInput(); Model.SwitchPreset(); break;
                case "Adjust table": CancelInput(); view.ToggleAdjust(true); break;
                case "Done": view.ToggleAdjust(false); break;
                case "Table up": Adjust(.025,0); break;
                case "Table down": Adjust(-.025,0); break;
                case "Closer": Adjust(0,-.025); break;
                case "Farther": Adjust(0,.025); break;
            }
        }
        void Adjust(double height, double distance)
        {
            CancelInput();
            Placement placement = Model.Snapshot.placement;
            placement.heightOffset = Math.Max(-.25,Math.Min(.25,placement.heightOffset+height));
            placement.distanceOffset = Math.Max(-.15,Math.Min(.25,placement.distanceOffset+distance));
            Model.PlacementChanged(); view.Place(headCamera,placement);
        }
        void CancelInput()
        {
            if (selected == "Seek") CheckpointRecording();
            for(int hand=0;hand<2;hand++)
            {
                if(pokeDown[hand])pokeQuietUntil[hand]=Time.unscaledTime+PinchQuietAfterPoke;
                pokeArmed[hand]=pokeDown[hand]=pinching[hand]=false;pokeTarget[hand]=null;
            }
            view.EndSelection(false);view.ClearPointers();hover=null; Model?.CancelSelection();
            owner = -1; selected = null; hands.ClearSelection();
        }
        void CheckPresence()
        {
            if (Time.unscaledTime < nextPresence) return;
            nextPresence = Time.unscaledTime+.15f;
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.TryGetFeatureValue(CommonUsages.userPresence,out bool worn)) present = worn;
            if (head.TryGetFeatureValue(CommonUsages.isTracked,out bool tracking))
            {
                if (tracking && !hadHeadTracking) QueuePlacement();
                hadHeadTracking = tracking;
            }
            SubsystemManager.GetSubsystems(displays);
            bool running = displays.Exists(display => display.running);
            if (running && !loggedRenderTarget)
            {
                foreach (var display in displays)
                {
                    if(!display.running || display.GetRenderPassCount()==0) continue;
                    display.GetRenderPass(0,out var pass);
                    Debug.Log($"GhostLab XR renderer {SystemInfo.graphicsDeviceType} qualityMsaa={QualitySettings.antiAliasing} eyeTargetMsaa={pass.renderTargetDesc.msaaSamples}");
                    loggedRenderTarget=true; break;
                }
            }
            xrWasRunning |= running;
            bool active = appFocused && !appPaused && present && (!xrWasRunning || running);
            ApplyLifecycle(active);
        }
        void QueuePlacement()
        {
            placementPending = true;
            placeAfter = Time.unscaledTime+.65f;
        }
        void ApplyLifecycle(bool active)
        {
            if (!loaded) return;
            if (active)
            {
                if (Model.Suspended) QueuePlacement();
                Model.Resume(); Recording?.SetSuspended(false); return;
            }
            if (Model.Suspended) return;
            wristPanel?.Close();
            room.Update(false);
            ClearMomentFocus();CancelInput(); DisconnectLive("Headset paused"); Recording?.SetSuspended(true); CheckpointRecording(); Model.Suspend();
            saves.Request(Model.Snapshot); lastSaveVersion = Model.SaveVersion;
            saves.FlushBounded();
        }
        void OnApplicationPause(bool paused) { appPaused = paused; ApplyLifecycle(!paused && appFocused && present); }
        void OnApplicationFocus(bool focused) { appFocused = focused; ApplyLifecycle(focused && !appPaused && present); }
        void OnDestroy()
        {
            view?.Notes?.Dispose();
            wristPanel?.Dispose();
            room?.Update(false);
            cancellation?.Cancel(); cancellation?.Dispose();
            DisconnectLive();
            hands.Input -= OnHandInput;
            if (loaded) { Recording?.Pause(); CheckpointRecording(); Model.Suspend(); saves.Request(Model.Snapshot); saves.FlushBounded(); }
            trail?.Dispose(); measuredRobot?.Dispose(); targetRobot?.Dispose();
        }
    }
}
