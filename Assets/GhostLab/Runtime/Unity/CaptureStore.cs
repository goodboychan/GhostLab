using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace GhostLab
{
    // Alternate slots so an interrupted replacement cannot destroy the previous playable clip.
    public sealed class CaptureStore
    {
        [Serializable] sealed class Slot { public int version=1; public long generation; public RecordedRun clip; }
        static readonly object Gate = new object();
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings { NullValueHandling=NullValueHandling.Ignore };
        readonly string directory;
        public CaptureStore(string directory) { this.directory=directory; }
        string PathFor(int i) => Path.Combine(directory,"motion-clip-"+i+".json");
        public static bool IsCapture(RecordedRun run)
        {
            if (run == null || run.sourceType!="Recorded" || run.targetSemantic!="NoTargetRecorded" ||
                run.runId==null || !run.runId.StartsWith("clip-",StringComparison.Ordinal) || !Guid.TryParseExact(run.runId.Substring(5),"N",out _) ||
                run.mappingVerified || string.IsNullOrWhiteSpace(run.robotId) || string.IsNullOrWhiteSpace(run.modelHash) ||
                string.IsNullOrWhiteSpace(run.calibrationId) || !Guid.TryParseExact(run.captureSession,"N",out _) ||
                !run.sourceTimeOriginSeconds.HasValue || run.samples==null || run.samples.Length<2 || run.samples.Length>1024 ||
                run.durationSeconds<=0 || run.durationSeconds>LiveCapture.Limit || run.maxInterpolationGapSeconds!=LiveCapture.MaxGap ||
                !run.IsValid(out _)) return false;
            long last=0;
            foreach (var s in run.samples)
            {
                if (!s.valid || !s.measuredValid || s.measuredRadians==null || s.targetRadians!=null || s.targetValid ||
                    s.targetGripperPercent.HasValue || !s.sourceSequence.HasValue || s.sourceSequence.Value<=last ||
                    s.measuredGripperPercent<0 || s.measuredGripperPercent>100 || s.gripperTicks<0 || s.gripperTicks>4095 ||
                    s.gripperTicks.HasValue==s.measuredGripperPercent.HasValue ||
                    (last>0 && s.sourceSequence.Value!=last+1 && !s.breakBefore)) return false;
                int mask=0;
                if (s.outsideRangeJoints!=null) foreach (string name in s.outsideRangeJoints)
                {
                    int id=name=="gripper"?5:Array.IndexOf(RecordedRun.CanonicalJoints,name);
                    if (id<0 || (mask & (1<<id))!=0) return false;
                    mask|=1<<id;
                }
                if (s.gripperTicks.HasValue!=((mask & 32)!=0)) return false;
                last=s.sourceSequence.Value;
            }
            return true;
        }
        Slot Read(string path)
        {
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length>1024*1024) throw new InvalidDataException("Clip file too large");
            var slot=JsonConvert.DeserializeObject<Slot>(File.ReadAllText(path));
            if (slot!=null && slot.version>1) throw new NotSupportedException("Recording was saved by a newer version");
            if (slot==null || slot.version!=1 || slot.generation<=0 || !IsCapture(slot.clip))
                throw new InvalidDataException("Damaged recorded clip");
            return slot;
        }
        (Slot slot,int index) LatestSlot(out string note)
        {
            Slot latest=null; int index=-1; note="";
            for (int i=0;i<2;i++)
            {
                Slot candidate;
                try { candidate=Read(PathFor(i)); }
                catch (Exception e) when (e is JsonException || e is InvalidDataException || e is OverflowException)
                { note="One clip file could not be read."; continue; }
                if (candidate!=null && (latest==null || candidate.generation>latest.generation)) { latest=candidate; index=i; }
            }
            return (latest,index);
        }
        public RecordedRun Load(out string note)
        { lock(Gate) return LatestSlot(out note).slot?.clip; }
        public void Save(RecordedRun clip)
        {
            if (!IsCapture(clip)) throw new InvalidDataException("Invalid captured motion");
            lock(Gate)
            {
                Directory.CreateDirectory(directory);
                var previous=LatestSlot(out _);
                string target=PathFor(previous.index==0?1:0);
                var slot=new Slot { generation=checked((previous.slot?.generation??0)+1),clip=clip };
                string tmp=target+".tmp";
                byte[] bytes=Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(slot,Settings));
                using (var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None))
                { file.Write(bytes,0,bytes.Length); file.Flush(true); }
                Read(tmp);
                if (File.Exists(target)) File.Delete(target);
                File.Move(tmp,target);
            }
        }
    }
}
