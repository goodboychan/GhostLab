using System;
using System.Collections.Generic;

namespace GhostLab
{
    [Serializable]
    public sealed class UndoRecord
    {
        public double height, committedHeight;
        public bool recoveredDraft;
        public UndoRecord() { }
        public UndoRecord(double height, double committedHeight, bool recovered)
        { this.height = height; this.committedHeight = committedHeight; recoveredDraft = recovered; }
    }
    [Serializable]
    public sealed class TaskDraft
    {
        public string taskId;
        public string taskVersion = TaskDefinition.Version;
        public string modelVersion = RobotDefinition.Version;
        public long revision;
        public double height = .10, committedHeight = .10;
        public bool recoveredDraft, tutorialSeen;
        public List<UndoRecord> undo = new List<UndoRecord>();
        public WorkState workState = WorkState.Editing;
        public double elapsed;
        public string planFingerprint;
    }
    [Serializable]
    public sealed class Placement
    {
        public double heightOffset, distanceOffset, displayScale = 1;
    }
    [Serializable]
    public sealed class SessionSnapshot
    {
        public const int CurrentSchemaVersion = 2;
        public const string SimulationSource = "Simulation", RecordedSource = "Recorded";
        public int schemaVersion = CurrentSchemaVersion, selectedTask;
        public string sourceMode = SimulationSource;
        public string selectedRunId;
        public string selectedReviewId;
        public bool reviewGuideCompleted;
        public double recordedPlaybackSeconds;
        public TaskDraft[] taskDrafts = {
            new TaskDraft { taskId = "lift_over" }, new TaskDraft { taskId = "higher_obstacle" }
        };
        public Placement placement = new Placement();

        public void MigrateLegacy()
        {
            if (schemaVersion != 1) return;
            // Only new display metadata is initialized. Existing virtual drafts,
            // histories and fingerprints retain their original meaning.
            schemaVersion = CurrentSchemaVersion;
            sourceMode = SimulationSource;
            selectedRunId = null;
            selectedReviewId = null;
            recordedPlaybackSeconds = 0;
        }

        public bool IsValid(out string reason)
        {
            reason = "Unsupported or damaged save";
            if (schemaVersion != CurrentSchemaVersion || selectedTask < 0 || selectedTask > 1 ||
                taskDrafts == null || taskDrafts.Length != 2 || placement == null) return false;
            if ((sourceMode != SimulationSource && sourceMode != RecordedSource) ||
                !Point.Finite(recordedPlaybackSeconds) || recordedPlaybackSeconds < 0 ||
                (selectedRunId != null && !ValidRunId(selectedRunId)) ||
                (selectedReviewId!=null && (selectedRunId==null || !Guid.TryParseExact(selectedReviewId,"N",out _))) ||
                (sourceMode == RecordedSource && selectedRunId == null) ||
                (selectedRunId == null && recordedPlaybackSeconds != 0)) return false;
            if (!InRange(placement.heightOffset, -.25, .25) || !InRange(placement.distanceOffset, -.15, .25) ||
                !InRange(placement.displayScale, .7, 1.3)) return false;
            for (int i = 0; i < 2; i++)
            {
                TaskDraft d = taskDrafts[i];
                if (d == null || d.taskId != TaskDefinition.Preset(i).Id || d.revision < 0 ||
                    !InRange(d.height, .08, .58) || !InRange(d.committedHeight, .08, .58) ||
                    !InRange(d.elapsed, 0, CompiledTrajectory.Duration) || d.undo == null || d.undo.Count > 64 ||
                    !Enum.IsDefined(typeof(WorkState), d.workState)) return false;
                foreach (UndoRecord entry in d.undo)
                    if (entry == null || !InRange(entry.height,.08,.58) || !InRange(entry.committedHeight,.08,.58)) return false;
            }
            reason = "";
            return true;
        }
        public static bool ValidRunId(string id) => !string.IsNullOrWhiteSpace(id) && id.Length <= 256;
        static bool InRange(double x, double min, double max) => Point.Finite(x) && x >= min && x <= max;
    }

    public sealed class Session
    {
        public SessionSnapshot Snapshot { get; }
        public RobotDefinition Robot { get; } = new RobotDefinition();
        public TaskDraft Draft => Snapshot.taskDrafts[Snapshot.selectedTask];
        public TaskDefinition Task => TaskDefinition.Preset(Snapshot.selectedTask);
        public CompiledTrajectory Plan { get; private set; }
        public ValidationReport Validation { get; private set; }
        public bool Suspended { get; private set; }
        public bool Dragging { get; private set; }
        public bool IssueReplay { get; private set; }
        public long SaveVersion { get; private set; }
        public string Notice { get; private set; } = "";
        public bool IsLive { get; private set; }
        public bool IsSimulation => !IsLive && Snapshot.sourceMode == SessionSnapshot.SimulationSource;
        public bool IsRecorded => !IsLive && Snapshot.sourceMode == SessionSnapshot.RecordedSource;
        public bool CanEdit => IsSimulation && !Suspended && (Draft.workState == WorkState.Editing || Draft.workState == WorkState.Checking);
        bool restorePaused;
        bool restoreCompleted;

        public Session(SessionSnapshot snapshot = null)
        {
            Snapshot = snapshot ?? new SessionSnapshot();
            Snapshot.MigrateLegacy();
            if (!Snapshot.IsValid(out string reason)) throw new ArgumentException(reason);
            foreach (TaskDraft d in Snapshot.taskDrafts)
            {
                if (d.taskVersion != TaskDefinition.Version || d.modelVersion != RobotDefinition.Version)
                {
                    d.taskVersion = TaskDefinition.Version; d.modelVersion = RobotDefinition.Version;
                    d.elapsed = 0; d.planFingerprint = null; d.workState = WorkState.Editing;
                    Notice = "Content changed. Recheck your draft.";
                }
            }
            Rebuild(true);
        }
        void Rebuild(bool restoring = false)
        {
            // An editing command replaces any stopped issue replay and its identity.
            if (!restoring) { IssueReplay = false; Draft.planFingerprint = null; Notice = ""; }
            WorkState previous = Draft.workState;
            Plan = new CompiledTrajectory(Robot, Task, Draft.height, Draft.revision);
            Validation = null;
            restorePaused = restoring && (previous == WorkState.Previewing || previous == WorkState.Paused) &&
                Draft.planFingerprint == Plan.Fingerprint;
            restoreCompleted = restoring && previous == WorkState.Completed && Draft.planFingerprint == Plan.Fingerprint;
            if (restoring && !restorePaused && !restoreCompleted && Draft.elapsed > 0)
            { Draft.elapsed = 0; Notice = previous == WorkState.Editing ? "Resume editing from the saved draft." : "Plan changed. Resume editing."; }
            // Keep durable replay intent while revalidation is pending. A second cold
            // launch must not interpret a transient checking state as a cancelled replay.
            Draft.workState = restorePaused ? WorkState.Paused :
                restoreCompleted ? WorkState.Completed : WorkState.Checking;
        }
        public bool AcceptValidation(CompiledTrajectory plan, ValidationReport report)
        {
            if (!IsSimulation || !ReferenceEquals(plan, Plan) || plan.Revision != Draft.revision ||
                plan.Fingerprint != Plan.Fingerprint || !report.Matches(Plan)) return false;
            Validation = report;
            if (restorePaused && report.Result == CheckResult.Pass)
                Draft.workState = WorkState.Paused;
            else if (restoreCompleted && report.Result == CheckResult.Pass)
            { Draft.workState = WorkState.Completed; Draft.elapsed = CompiledTrajectory.Duration; }
            else
            {
                Draft.workState = WorkState.Editing;
                Draft.elapsed = 0;
            }
            restorePaused = false;
            restoreCompleted = false;
            return true;
        }
        public bool BeginDrag()
        {
            if (!CanEdit || Dragging) return false;
            if (IssueReplay) { IssueReplay = false; Draft.elapsed = 0; Draft.planFingerprint = null; }
            Dragging = true; Draft.tutorialSeen = true; return true;
        }
        public bool Move(double height)
        {
            if (!Dragging || !Point.Finite(height)) return false;
            height = Math.Max(Task.MinHeight, Math.Min(Task.MaxHeight, height));
            if (Math.Abs(height - Draft.height) < .0001) return false;
            Draft.height = height;
            Draft.revision++;
            Rebuild();
            return true;
        }
        public void Release()
        {
            if (!Dragging) return;
            Dragging = false;
            CommitCandidate();
        }
        void CommitCandidate()
        {
            if (Math.Abs(Draft.height - Draft.committedHeight) > 1e-7)
            {
                Draft.undo.Add(new UndoRecord(Draft.committedHeight,Draft.committedHeight,false));
                if (Draft.undo.Count > 64) Draft.undo.RemoveAt(0);
            }
            Draft.committedHeight = Draft.height;
            Draft.recoveredDraft = false;
            SaveVersion++;
        }
        public void CancelSelection()
        {
            if (!Dragging) return;
            Dragging = false;
            Draft.recoveredDraft = Math.Abs(Draft.height - Draft.committedHeight) > 1e-7;
            Notice = "Bring your hand back, then grab again";
            SaveVersion++;
        }
        public void CheckpointDrag()
        {
            if (!Dragging) return;
            Draft.recoveredDraft = Math.Abs(Draft.height - Draft.committedHeight) > 1e-7;
            SaveVersion++;
        }
        public void Undo()
        {
            if (!CanEdit) return;
            CancelSelection();
            if (Draft.recoveredDraft)
            { Draft.height = Draft.committedHeight; Draft.recoveredDraft = false; }
            else if (Draft.undo.Count > 0)
            {
                UndoRecord record = Draft.undo[Draft.undo.Count - 1];
                Draft.height = record.height;
                Draft.undo.RemoveAt(Draft.undo.Count - 1);
                Draft.committedHeight = record.committedHeight;
                Draft.recoveredDraft = record.recoveredDraft;
            }
            else return;
            Draft.revision++; Draft.elapsed = 0; Rebuild(); SaveVersion++;
        }
        public void Reset()
        {
            if (!CanEdit) return;
            CancelSelection();
            // Reset is a command from the visible candidate, including a recovered draft.
            Draft.undo.Add(new UndoRecord(Draft.height,Draft.committedHeight,Draft.recoveredDraft));
            if (Draft.undo.Count > 64) Draft.undo.RemoveAt(0);
            Draft.height = Draft.committedHeight = Task.InitialHeight;
            Draft.recoveredDraft = false; Draft.revision++; Draft.elapsed = 0;
            Rebuild(); SaveVersion++;
        }
        public bool Preview(bool showIssue = false)
        {
            if (!CanEdit || Dragging || Validation == null || !Validation.Matches(Plan)) return false;
            if (showIssue ? Validation.Result == CheckResult.Pass : Validation.Result != CheckResult.Pass) return false;
            if (!showIssue && Draft.recoveredDraft) CommitCandidate();
            Draft.elapsed = 0; Draft.workState = WorkState.Previewing;
            Draft.planFingerprint = Plan.Fingerprint; Draft.tutorialSeen = true;
            IssueReplay = showIssue; Notice = ""; SaveVersion++;
            return true;
        }
        public void Tick(double delta)
        {
            if (!IsSimulation || Suspended || Draft.workState != WorkState.Previewing || !Point.Finite(delta) || delta < 0) return;
            double end = IssueReplay ? Math.Max(0, Validation.FirstIssueTime - .012) : CompiledTrajectory.Duration;
            Draft.elapsed = Math.Min(end, Draft.elapsed + delta);
            if (Draft.elapsed < end) return;
            if (IssueReplay) { Draft.workState = WorkState.Editing; Notice = Validation.Reason; }
            else
            {
                Pose pose = Plan.EvaluateAt(Draft.elapsed);
                bool passed = Validation.Matches(Plan) && Validation.Result == CheckResult.Pass &&
                    pose.Released && pose.Result == CheckResult.Pass && (pose.Payload - Task.GoalPayload).Length <= Task.GoalTolerance;
                Draft.workState = passed ? WorkState.Completed : WorkState.Paused;
                Notice = passed ? "Motion complete" : "Placement could not be confirmed";
            }
            SaveVersion++;
        }
        public void PauseOrContinue()
        {
            if (!IsSimulation || Suspended || IssueReplay) return;
            if (Draft.workState == WorkState.Previewing) Draft.workState = WorkState.Paused;
            else if (Draft.workState == WorkState.Paused && Validation != null &&
                Validation.Result == CheckResult.Pass && Validation.Matches(Plan))
                Draft.workState = WorkState.Previewing;
            else return;
            SaveVersion++;
        }
        public void Edit()
        {
            if (!IsSimulation) return;
            restorePaused = false; restoreCompleted = false;
            CancelSelection(); IssueReplay = false; Draft.elapsed = 0;
            Draft.workState = Validation == null ? WorkState.Checking : WorkState.Editing;
            Draft.planFingerprint = null; Notice = ""; SaveVersion++;
        }
        public void Suspend()
        {
            if (Suspended) return;
            Suspended = true; CancelSelection();
            if (IssueReplay) Edit();
            else if (Draft.workState == WorkState.Previewing) Draft.workState = WorkState.Paused;
            SaveVersion++;
        }
        public void Resume() { Suspended = false; }
        public void SwitchPreset()
        {
            if (!IsSimulation) return;
            CancelSelection();
            if (IssueReplay) Edit();
            if (Draft.workState == WorkState.Previewing) Draft.workState = WorkState.Paused;
            Snapshot.selectedTask = 1 - Snapshot.selectedTask;
            Draft.revision++;
            IssueReplay = false; Rebuild(true); SaveVersion++;
        }
        public void PlacementChanged()
        { CancelSelection(); SaveVersion++; }

        public bool SelectRecordedRun(string runId)
        {
            if (!SessionSnapshot.ValidRunId(runId)) throw new ArgumentException("Invalid recorded run ID", nameof(runId));
            if (IsRecorded && Snapshot.selectedRunId == runId) return false;
            PrepareSourceChange();
            IsLive = false;
            if (Snapshot.selectedRunId != runId) {Snapshot.recordedPlaybackSeconds = 0; Snapshot.selectedReviewId=null;}
            Snapshot.selectedRunId = runId;
            Snapshot.sourceMode = SessionSnapshot.RecordedSource;
            Rebuild(true); SaveVersion++;
            return true;
        }

        public void SelectReview(string id)
        {
            if (id!=null && (!IsRecorded || !Guid.TryParseExact(id,"N",out _))) throw new ArgumentException("Invalid review");
            if (Snapshot.selectedReviewId==id) return;
            Snapshot.selectedReviewId=id; SaveVersion++;
        }
        public void CompleteReviewGuide()
        {
            if(Snapshot.reviewGuideCompleted)return;
            Snapshot.reviewGuideCompleted=true; SaveVersion++;
        }
        public bool ShowSimulation()
        {
            if (IsSimulation) return false;
            PrepareSourceChange();
            IsLive = false;
            Snapshot.sourceMode = SessionSnapshot.SimulationSource;
            Rebuild(true); SaveVersion++;
            return true;
        }

        // A live subscription exists only in memory. A cold launch opens the last local source.
        public void ObserveLive()
        {
            if (IsLive) return;
            PrepareSourceChange();
            IsLive = true;
            Rebuild(true);
            SaveVersion++;
        }

        public bool SetRecordedPlaybackPosition(double seconds)
        {
            if (!IsRecorded || !Point.Finite(seconds) || seconds < 0) return false;
            if (Snapshot.recordedPlaybackSeconds == seconds) return false;
            Snapshot.recordedPlaybackSeconds = seconds; SaveVersion++;
            return true;
        }

        void PrepareSourceChange()
        {
            CancelSelection();
            if (IssueReplay)
            {
                IssueReplay = false; Draft.elapsed = 0; Draft.planFingerprint = null;
                Draft.workState = WorkState.Editing;
            }
            else if (Draft.workState == WorkState.Previewing) Draft.workState = WorkState.Paused;
        }
    }

    // Tracking loss is a cancellation. Valid open fingers must precede every fresh grab.
    public sealed class GripGate
    {
        public enum Edge { None, Press, Release, Cancel }
        bool ready, down;
        double neutralTime;
        public Edge Sample(bool valid, bool pinched, double delta)
        {
            if (!valid)
            {
                bool wasDown = down; Reset();
                return wasDown ? Edge.Cancel : Edge.None;
            }
            if (!ready)
            {
                neutralTime = pinched ? 0 : neutralTime + delta;
                ready = neutralTime >= .12;
                return Edge.None;
            }
            if (pinched == down) return Edge.None;
            down = pinched;
            return down ? Edge.Press : Edge.Release;
        }
        public void Reset() { ready = false; down = false; neutralTime = 0; }
    }
}
