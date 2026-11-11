using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace GhostLab
{
    [Serializable, JsonObject(ItemRequired=Required.Always)]
    public sealed class SavedMoment
    {
        public const string OnDevice="On-device analysis",Example="Meta · Example",MetaSaved="Meta · Saved";
        public string parentId,provenance;
        [JsonProperty(Required=Required.Default)] public string model;
        public double evidenceStart,evidenceEnd;
        public MotionFact fact;
        public MotionLine line;

        [JsonIgnore] public string Title=>FormattableString.Invariant($"{MotionEvidence.EventLabel(fact,true)} · {fact.time:0.00}s");

        public bool Valid(double duration)
        {
            return Guid.TryParseExact(parentId,"N",out _) && Point.Finite(evidenceStart) && Point.Finite(evidenceEnd) &&
                evidenceStart>=0 && evidenceEnd<=duration && evidenceStart<evidenceEnd &&
                fact!=null && MotionEvidence.KnownJoint(fact.joint) && !string.IsNullOrEmpty(fact.id) &&
                fact.time>=evidenceStart && fact.time<=evidenceEnd && Point.Finite(fact.from) && Point.Finite(fact.value) &&
                Point.Finite(fact.to) && MotionEvidence.ValidLines(new[]{fact},new[]{line}) &&
                (provenance==OnDevice ? model==null : (provenance==Example || provenance==MetaSaved) && !string.IsNullOrWhiteSpace(model));
        }
        internal string CardId(string run,string tag)
        {
            // Replaying and saving the same observation can be retried without adding another card.
            var identity=JsonConvert.SerializeObject(new object[]{"moment-v1",run,tag,parentId,evidenceStart,evidenceEnd,
                fact.joint,fact.kind,fact.time,fact.from,fact.value,fact.to,provenance,model,line.sentence});
            using var hash=SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(identity)),0,16).Replace("-","").ToLowerInvariant();
        }
        public bool SupportedBy(RecordedPlayback source)=>Valid(source.Duration) &&
            MotionEvidence.SupportsObservation(source,evidenceStart,evidenceEnd,fact);
    }

    [Serializable, JsonObject(ItemRequired=Required.Always)]
    public sealed class SavedReview
    {
        public int version;
        public string id, runId, tag;
        public double start, end, cursor, speed, duration;
        public DateTime savedUtc;
        [JsonProperty(Required=Required.Default,NullValueHandling=NullValueHandling.Ignore)] public SavedMoment moment;
        public static readonly string[] Tags={"Interest","Recheck","Share"};

        public bool Valid()
        {
            bool kind=version==1 && moment==null || version==2 && moment!=null && moment.Valid(duration) &&
                cursor==moment.fact.time && speed==RecordedPlayback.MomentSpeed &&
                Math.Abs(start-Math.Max(moment.evidenceStart,cursor-RecordedPlayback.LeadSeconds))<=1e-7 &&
                Math.Abs(end-Math.Min(moment.evidenceEnd,cursor+RecordedPlayback.TailSeconds))<=1e-7;
            return kind && Guid.TryParseExact(id,"N",out _) && SessionSnapshot.ValidRunId(runId) &&
                Array.IndexOf(Tags,tag)>=0 && Point.Finite(duration) && duration>0 &&
                Point.Finite(start) && Point.Finite(end) && start>=0 && end>start && end<=duration &&
                Point.Finite(cursor) && cursor>=0 && cursor<=duration && (speed==1 || speed==.25) && savedUtc!=default;
        }
        public void Restore(RecordedPlayback player)
        {
            if (!Valid() || player.RunId!=runId || Math.Abs(duration-player.Duration)>1e-6 ||
                (moment!=null && !moment.SupportedBy(player)))
                throw new InvalidDataException("Review and source do not match");
            ApplySelection(player);
        }
        internal void ApplySelection(RecordedPlayback player)
        {
            player.ClearRange();
            player.Seek(start); player.MarkStart();
            player.Seek(end); player.MarkEnd();
            if (player.Speed!=speed) player.ToggleSpeed();
            player.Seek(cursor);
        }
    }

    public sealed class ReviewStore
    {
        readonly string directory;
        static readonly object Gate=new object();
        public ReviewStore(string home) { directory=Path.Combine(home,"reviews"); }
        string ClipPath(string id)
        {
            if (id==null || !id.StartsWith("clip-",StringComparison.Ordinal) || !Guid.TryParseExact(id.Substring(5),"N",out _))
                throw new InvalidDataException("Invalid clip identity");
            return Path.Combine(directory,id+".json");
        }
        static T Read<T>(string path,int maxBytes)
        {
            if (new FileInfo(path).Length>maxBytes) throw new InvalidDataException("Review file too large");
            return JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
        }
        // The temporary file lives on the same filesystem. A card is published only after its source is durable.
        internal static void Publish(string path,object value,bool replace=false)
        {
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                var bytes=Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(value,new JsonSerializerSettings{NullValueHandling=NullValueHandling.Ignore}));
                using (var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                { f.Write(bytes,0,bytes.Length); f.Flush(true); }
                if(replace && File.Exists(path))File.Replace(temp,path,null);
                else File.Move(temp,path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        public RecordedRun LoadClip(string id)
        {
            var clip=Read<RecordedRun>(ClipPath(id),1024*1024);
            if (!CaptureStore.IsCapture(clip) || clip.runId!=id) throw new InvalidDataException("Pinned clip unavailable");
            return clip;
        }
        public List<SavedReview> List(out string notice)
        {
            var cards=new List<SavedReview>(); notice="";
            if (!Directory.Exists(directory)) return cards;
            foreach (var path in Directory.EnumerateFiles(directory,"review-*.json"))
            {
                try
                {
                    var card=Read<SavedReview>(path,8192);
                    if (card==null || !card.Valid() || Path.GetFileName(path)!="review-"+card.id+".json")
                        throw new InvalidDataException("Invalid review");
                    cards.Add(card);
                }
                catch (Exception e) when (e is IOException || e is JsonException || e is InvalidDataException)
                { notice="Some saved reviews are unavailable"; }
            }
            cards.Sort((a,b)=>{int cmp=b.savedUtc.CompareTo(a.savedUtc);return cmp!=0?cmp:string.CompareOrdinal(a.id,b.id);});
            return cards;
        }
        public SavedReview Save(RecordedPlayback source,RecordedRun clip,string exampleId,string tag,SavedMoment moment=null)
        {
            if(moment!=null && (source.Moment!=RecordedPlayback.MomentPhase.Finished || !moment.SupportedBy(source) ||
                source.MomentTime!=moment.fact.time))
                throw new InvalidDataException("Replay the selected note to the end first");
            var review=new SavedReview {version=moment==null?1:2,id=moment?.CardId(source.RunId,tag)??Guid.NewGuid().ToString("N"),
                savedUtc=DateTime.UtcNow,runId=source.RunId,tag=tag,duration=source.Duration,moment=moment,
                start=moment==null?source.RangeStart:source.MomentStart,end=moment==null?source.RangeEnd:source.MomentEnd,
                cursor=moment?.fact.time??source.Elapsed,speed=moment==null?source.Speed:RecordedPlayback.MomentSpeed};
            if (!review.Valid() || (moment==null && !source.HasRange)) throw new InvalidDataException("Set a review interval first");
            lock(Gate)
            {
                Directory.CreateDirectory(directory);
                if (source.RunId!=exampleId)
                {
                    if (!CaptureStore.IsCapture(clip) || clip.runId!=source.RunId) throw new InvalidDataException("Original clip unavailable");
                    string pinned=ClipPath(clip.runId);
                    if (!File.Exists(pinned)) Publish(pinned,clip);
                    var stored=LoadClip(clip.runId);
                    if (stored.captureSession!=clip.captureSession || stored.durationSeconds!=clip.durationSeconds ||
                        stored.samples.Length!=clip.samples.Length || stored.capturedUtc!=clip.capturedUtc ||
                        stored.samples[0].sourceSequence!=clip.samples[0].sourceSequence)
                        throw new InvalidDataException("Clip identity conflict");
                }
                string path=Path.Combine(directory,"review-"+review.id+".json");
                if(moment!=null && File.Exists(path))
                {
                    var previous=Read<SavedReview>(path,8192);
                    if(previous==null || !previous.Valid() || previous.id!=review.id ||
                        previous.moment?.CardId(previous.runId,previous.tag)!=review.id)throw new InvalidDataException("Moment card mismatch");
                    return previous;
                }
                Publish(path,review);
            }
            return review;
        }
    }
}
