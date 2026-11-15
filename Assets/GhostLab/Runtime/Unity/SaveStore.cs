using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GhostLab
{
    public sealed class SaveStore
    {
        readonly string directory;
        readonly object gate = new object();
        public SaveStore(string directory) { this.directory = directory; }
        public string CurrentPath => Path.Combine(directory, "session.json");
        string BackupPath => Path.Combine(directory, "session.previous.json");
        public string WriteMethod { get; private set; } = "Not yet tested";

        public static SessionSnapshot Decode(string json)
        {
            var root = JObject.Parse(json);
            if (root["schemaVersion"]?.Type != JTokenType.Integer ||
                !int.TryParse(root["schemaVersion"].ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int version) ||
                (version != 1 && version != SessionSnapshot.CurrentSchemaVersion) ||
                root["selectedTask"]?.Type != JTokenType.Integer || root["placement"] is not JObject placement ||
                root["taskDrafts"] is not JArray drafts ||
                drafts.Count != 2) throw new InvalidDataException("Unknown schema or incomplete snapshot");
            foreach (JToken draft in drafts)
            {
                if (draft is not JObject) throw new InvalidDataException("Invalid task draft");
                foreach (string key in new[] { "taskId", "taskVersion", "modelVersion", "revision", "height",
                    "committedHeight", "recoveredDraft", "undo", "workState", "elapsed", "tutorialSeen" })
                    if (draft[key] == null) throw new InvalidDataException("Missing " + key);
            }
            foreach (string key in new[] { "heightOffset", "distanceOffset", "displayScale" })
                if (placement[key] == null) throw new InvalidDataException("Missing placement " + key);
            if (version == SessionSnapshot.CurrentSchemaVersion &&
                (root["sourceMode"]?.Type != JTokenType.String ||
                 root["selectedRunId"] == null ||
                 (root["selectedRunId"].Type != JTokenType.String && root["selectedRunId"].Type != JTokenType.Null) ||
                 root["recordedPlaybackSeconds"] == null ||
                 (root["recordedPlaybackSeconds"].Type != JTokenType.Integer && root["recordedPlaybackSeconds"].Type != JTokenType.Float)))
                throw new InvalidDataException("Missing or invalid recorded-source metadata");
            if (version == 1)
            {
                // Extension fields in a legacy file cannot confer execution intent
                // or turn an old DemoArm draft into a recorded SO-101 source.
                root["sourceMode"] = SessionSnapshot.SimulationSource;
                root["selectedRunId"] = JValue.CreateNull();
                root["recordedPlaybackSeconds"] = 0;
            }
            SessionSnapshot snapshot = root.ToObject<SessionSnapshot>();
            snapshot.MigrateLegacy();
            if (!snapshot.IsValid(out string reason)) throw new InvalidDataException(reason);
            return snapshot;
        }
        public static string Encode(SessionSnapshot snapshot)
        {
            if (!snapshot.IsValid(out string reason)) throw new InvalidDataException(reason);
            return JsonConvert.SerializeObject(snapshot, Formatting.Indented);
        }
        // True when the last Load found a current or previous session file, even an unreadable one.
        // A fresh draft is still returned when nothing was found, so callers cannot test for null.
        public bool HadSavedSession { get; private set; }
        public SessionSnapshot Load(out string notice)
        {
            lock (gate)
            {
                Directory.CreateDirectory(directory);
                notice = "";
                HadSavedSession = false;
                bool newerSaveFound = false;
                foreach (string path in new[] { CurrentPath, BackupPath })
                {
                    if (!File.Exists(path)) continue;
                    HadSavedSession = true;
                    try
                    {
                        string json = File.ReadAllText(path);
                        if (HasFutureSchema(json))
                        {
                            newerSaveFound = true;
                            notice = "A newer app saved this session. Saving is disabled to preserve it.";
                            continue;
                        }
                        SessionSnapshot result = Decode(json);
                        if (path == BackupPath)
                            notice = newerSaveFound ? "Opened the previous draft. A newer save is preserved; saving is disabled." :
                                "Recovered the previous saved draft.";
                        return result;
                    }
                    catch (Exception e) when (e is IOException || e is JsonException || e is InvalidDataException ||
                        e is ArgumentException || e is FormatException || e is OverflowException)
                    {
                        if (!newerSaveFound) notice = "Save could not be read. A fresh draft is open.";
                        // Preserve invalid/unknown-schema bytes without feeding them back into the valid backup.
                        File.Copy(path, path + ".unreadable-" + Guid.NewGuid().ToString("N"), false);
                    }
                }
                return new SessionSnapshot();
            }
        }
        public void Write(string json)
        {
            lock (gate)
            {
                json = Encode(Decode(json));
                foreach (string path in new[] { CurrentPath, BackupPath })
                    if (File.Exists(path) && HasFutureSchema(File.ReadAllText(path)))
                        throw new InvalidDataException("A newer app saved this session. Saving is disabled to preserve it.");
                Directory.CreateDirectory(directory);
                string temporary = Path.Combine(directory, "session.tmp");
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                Decode(File.ReadAllText(temporary));
                bool validCurrent = false;
                if (File.Exists(CurrentPath))
                {
                    try { Decode(File.ReadAllText(CurrentPath)); validCurrent = true; }
                    catch (Exception e) when (e is IOException || e is JsonException || e is InvalidDataException ||
                        e is ArgumentException || e is FormatException || e is OverflowException) { }
                }
                if (validCurrent)
                {
                    try
                    {
                        File.Replace(temporary, CurrentPath, BackupPath);
                        WriteMethod = "File.Replace + previous valid backup";
                        return;
                    }
                    catch (PlatformNotSupportedException) { }
                    catch (IOException) { }
                    // If rename-over-existing is unavailable, a durable valid backup remains recoverable.
                    File.Copy(CurrentPath, BackupPath, true);
                }
                else if (File.Exists(CurrentPath))
                    File.Copy(CurrentPath,CurrentPath+".unreadable-"+Guid.NewGuid().ToString("N"),false);
                if (File.Exists(CurrentPath)) File.Delete(CurrentPath);
                File.Move(temporary, CurrentPath);
                WriteMethod = "Same-directory rename with recoverable backup";
            }
        }

        static bool HasFutureSchema(string json)
        {
            try
            {
                JToken version = JObject.Parse(json)["schemaVersion"];
                if (version?.Type != JTokenType.Integer) return false;
                return !long.TryParse(version.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long number) ||
                    number > SessionSnapshot.CurrentSchemaVersion;
            }
            catch (JsonException) { return false; }
        }
    }

    public sealed class SaveQueue
    {
        readonly SaveStore store;
        Task writer = Task.CompletedTask;
        string pending;
        long requested, running, completed;
        public string Status { get; private set; } = "Not saved";
        public string LastError { get; private set; }
        public SaveQueue(SaveStore store) { this.store = store; }
        public void Request(SessionSnapshot snapshot)
        {
            pending = SaveStore.Encode(snapshot); requested++;
            Status = "Saving"; LastError = null;
            Pump();
        }
        public void Pump()
        {
            if (!writer.IsCompleted) return;
            if (writer.IsFaulted)
            {
                LastError = writer.Exception?.GetBaseException().Message;
                Status = "Save failed";
                writer = Task.CompletedTask;
                running = completed;
            }
            else if (running > completed)
            {
                completed = running;
                if (completed == requested) Status = "Saved";
            }
            if (pending == null) return;
            string json = pending; pending = null;
            running = requested;
            writer = Task.Run(() => store.Write(json));
        }
        public void FlushBounded(int milliseconds = 350)
        {
            Pump();
            try { writer.Wait(milliseconds); } catch (AggregateException) { }
            Pump();
            try { writer.Wait(milliseconds); } catch (AggregateException) { }
            Pump();
        }
    }
}
