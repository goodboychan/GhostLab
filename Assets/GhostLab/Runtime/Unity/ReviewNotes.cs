using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace GhostLab
{
    internal sealed class ReviewNotes : IDisposable
    {
        [Serializable] internal sealed class Request { public int version=1; public string source;public bool mappingVerified;public MotionFact[] facts; }
        [Serializable] internal sealed class Reply { public int version; public string model; public MotionLine[] lines; public MotionFact[] facts; }
        [Serializable] sealed class Stored
        {
            public int analysisVersion;
            public string cardId,runId,sourceType,robotProfile,mappingId,modelHash,calibrationId,origin;
            public bool mappingVerified;
            public double start,end;
            public MotionFact[] facts;
            public Reply reply;
        }
        [Serializable] sealed class Pair { public int version,port; public string host,token,certificateSha256; }
        [Serializable] sealed class PublicGateway { public string endpoint,runId; }
        sealed class PinnedCertificate : CertificateHandler
        {
            readonly string pin;
            public PinnedCertificate(string pin){this.pin=pin;}
            protected override bool ValidateCertificate(byte[] bytes)=>Digest(bytes)==pin;
        }
        readonly string home;
        readonly MonoBehaviour owner;
        readonly PublicGateway publicGateway;
        readonly HashSet<string> attempted=new HashSet<string>();
        readonly Dictionary<string,UnityWebRequest> running=new Dictionary<string,UnityWebRequest>();
        public string CardId {get;private set;}
        public string Status {get;private set;}="";
        public bool CanRetry {get;private set;}
        public int Count=>lines.Length;
        internal BundledMotionReview Bundle {get;set;}
        MotionFact[] facts=Array.Empty<MotionFact>();
        MotionLine[] lines=Array.Empty<MotionLine>();
        string[] labels=Array.Empty<string>();
        string body,path,shownSource,shownModel;
        Stored context;
        public ReviewNotes(string directory,MonoBehaviour owner)
        {
            home=directory;this.owner=owner;
            var asset=Resources.Load<TextAsset>("SO101/judge-gateway");
            if(asset)
            {
                var cfg=JsonConvert.DeserializeObject<PublicGateway>(asset.text);
                if(cfg!=null && Uri.TryCreate(cfg.endpoint,UriKind.Absolute,out var url) && url.Scheme=="https" &&
                    url.UserInfo.Length==0 && url.Query.Length==0 && url.Fragment.Length==0 && url.AbsolutePath=="/v1/judge-notes")publicGateway=cfg;
            }
        }
        static string Digest(byte[] data)
        {using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();}
        public string Label(int i)=>labels[i];
        public MotionFact FactAt(int i)=>Array.Find(facts,f=>f.id==lines[i].eventId);
        public double TimeAt(int i)=>FactAt(i).time;
        public SavedMoment Snapshot(SavedReview card,int index)
        {
            if(card==null || CardId!=card.id || index<0 || index>=Count)throw new InvalidOperationException("The selected note changed");
            return card.moment??new SavedMoment{parentId=card.id,evidenceStart=card.start,evidenceEnd=card.end,
                fact=FactAt(index),line=lines[index],provenance=shownSource,model=shownModel};
        }
        void Show(MotionLine[] value,string status,bool retry=false,string model=null)
        {
            lines=value;Status=status;shownSource=status;shownModel=model;CanRetry=retry;labels=new string[value.Length];
            for(int i=0;i<labels.Length;i++)
            {
                var fact=FactAt(i);
                labels[i]="<color=#ACDFCF><b>"+fact.time.ToString("0.00",CultureInfo.InvariantCulture)+"s · "+
                    MotionEvidence.JointLabel(fact)+"</b></color>\n<nobr>"+MotionEvidence.CardBody(fact,value[i].sentence)+"</nobr>";
            }
        }
        public void Select(SavedReview card,RecordedPlayback source)
        {
            CardId=card?.id;facts=Array.Empty<MotionFact>();body=path=null;context=null;
            Show(Array.Empty<MotionLine>(),card==null?"":"Original clip unavailable");
            if(card==null || source==null)return;
            if(card.moment!=null)
            {
                var saved=card.moment;
                if(!saved.SupportedBy(source)){Status="Original moment unavailable";return;}
                facts=new[]{saved.fact};Show(new[]{saved.line},saved.provenance,model:saved.model);return;
            }
            facts=MotionEvidence.Extract(source,card.start,card.end);
            if(facts.Length==0){Status="No joint readings in this range";return;}
            if(card.id==BundledMotionReview.Id && Bundle!=null && Bundle.Matches(facts))
            {Show(Bundle.reply.lines,SavedMoment.Example,model:Bundle.reply.model);return;}
            body=JsonConvert.SerializeObject(new Request{source=source.SourceType,mappingVerified=source.MappingVerified,facts=facts});
            context=new Stored{analysisVersion=1,cardId=card.id,runId=source.RunId,start=card.start,end=card.end,sourceType=source.SourceType,
                robotProfile=source.RobotProfileId,mappingId=source.MappingId,modelHash=source.ModelHash,calibrationId=source.CalibrationId,
                mappingVerified=source.MappingVerified,facts=facts};
            path=Path.Combine(home,"reviews","notes-"+card.id+".json");
            try
            {
                if(File.Exists(path)&&new FileInfo(path).Length<8192)
                {
                    var saved=JsonConvert.DeserializeObject<Stored>(File.ReadAllText(path));
                    if(saved!=null && saved.analysisVersion==1 && saved.cardId==card.id && saved.runId==source.RunId &&
                        saved.start==card.start && saved.end==card.end && saved.sourceType==source.SourceType && saved.robotProfile==source.RobotProfileId &&
                        saved.mappingId==source.MappingId && saved.modelHash==source.ModelHash && saved.calibrationId==source.CalibrationId &&
                        saved.mappingVerified==source.MappingVerified && MotionEvidence.SupportsStoredFacts(source,card.start,card.end,saved.facts,facts)
                        && Valid(saved.reply,saved.facts))
                    {
                        facts=saved.facts;
                        bool copied=saved.origin=="example" || (saved.origin==null && IsBundleRange(card) &&
                            JsonConvert.SerializeObject(saved.reply.lines)==JsonConvert.SerializeObject(Bundle.reply.lines));
                        Show(saved.reply.lines,copied?SavedMoment.Example:SavedMoment.MetaSaved,model:saved.reply.model);return;
                    }
                }
            }
            catch(Exception e) when(e is IOException || e is JsonException || e is UnauthorizedAccessException) {}
            if(IsBundleRange(card) && Bundle.Matches(facts))
            {
                context.reply=Bundle.reply;context.origin="example";
                try {Directory.CreateDirectory(Path.GetDirectoryName(path));ReviewStore.Publish(path,context,true);}
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){Debug.LogWarning("GhostLab example note cache unavailable");}
                Show(Bundle.reply.lines,SavedMoment.Example,model:Bundle.reply.model);return;
            }
            Show(MotionEvidence.Local(facts),SavedMoment.OnDevice,true);
            if(running.ContainsKey(card.id)){Status="Generating with Meta…";CanRetry=false;}
            else if(!attempted.Contains(card.id)) RequestNotes();
        }
        bool IsBundleRange(SavedReview card)=>Bundle!=null && card.runId==Bundle.card.runId && card.start==Bundle.card.start && card.end==Bundle.card.end;
        static bool Valid(Reply reply,MotionFact[] facts)=>reply!=null && reply.version==1 &&
            !string.IsNullOrWhiteSpace(reply.model) && MotionEvidence.ValidLines(facts,reply.lines);
        public void RequestNotes()
        {
            if(CardId==null||facts.Length==0||!CanRetry||running.ContainsKey(CardId))return;
            attempted.Add(CardId);
            try
            {
                string config=Path.Combine(home,"motion-notes-device.json");
                Pair pair=null;string endpoint,requestBody;
                if(File.Exists(config))
                {
                    if(new FileInfo(config).Length>2048)throw new InvalidDataException();
                    pair=JsonConvert.DeserializeObject<Pair>(File.ReadAllText(config));
                    if(pair==null || pair.version!=1 || !IPAddress.TryParse(pair.host,out IPAddress ip) || ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork ||
                        pair.port<1 || pair.port>65535 || pair.certificateSha256?.Length!=64 || string.IsNullOrEmpty(pair.token) || pair.token.Length>128)
                        throw new InvalidDataException();
                    endpoint="https://"+ip+":"+pair.port+"/v1/motion-notes";requestBody=body;
                }
                else if(publicGateway!=null && publicGateway.runId==context.runId && context.sourceType=="Recorded")
                {
                    endpoint=publicGateway.endpoint;
                    requestBody=JsonConvert.SerializeObject(new {version=1,runId=context.runId,start=context.start,end=context.end});
                }
                else {Status="On-device analysis";CanRetry=false;return;}
                var request=new UnityWebRequest(endpoint,"POST");
                request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(requestBody));request.downloadHandler=new DownloadHandlerBuffer();
                request.redirectLimit=0;request.timeout=45;request.SetRequestHeader("Content-Type","application/json");
                if(pair!=null){request.certificateHandler=new PinnedCertificate(pair.certificateSha256);request.SetRequestHeader("Authorization","Bearer "+pair.token);}
                running.Add(CardId,request);CanRetry=false;Status="Generating with Meta…";
                owner.StartCoroutine(Fetch(context,path,request,pair==null));
            }
            catch(Exception e) when(e is IOException || e is InvalidDataException || e is JsonException || e is UnauthorizedAccessException || e is ArgumentException)
            {Status="On-device analysis";CanRetry=true;}
        }
        IEnumerator Fetch(Stored pending,string destination,UnityWebRequest request,bool publicRequest)
        {
            string id=pending.cardId;
            using(request)
            {
                try {
                    yield return request.SendWebRequest();
                    if(request.result!=UnityWebRequest.Result.Success)
                    {
                        if(CardId==id){Status="On-device analysis";CanRetry=true;}
                        Debug.Log("GhostLab notes gateway status="+request.responseCode);
                        yield break;
                    }
                    try
                    {
                        var bytes=request.downloadHandler.data;
                        if(bytes==null || bytes.Length>8192)throw new InvalidDataException();
                        var reply=JsonConvert.DeserializeObject<Reply>(Encoding.UTF8.GetString(bytes));
                        if(!Valid(reply,pending.facts) || (publicRequest && !MotionEvidence.SameFacts(pending.facts,reply.facts)))throw new InvalidDataException();
                        Directory.CreateDirectory(Path.GetDirectoryName(destination));
                        pending.reply=reply;ReviewStore.Publish(destination,pending,true);
                        if(CardId==id)Show(reply.lines,SavedMoment.MetaSaved,model:reply.model);
                        Debug.Log("GhostLab notes saved card="+id+" model="+reply.model+" count="+reply.lines.Length);
                    }
                    catch(Exception e) when(e is IOException||e is JsonException||e is UnauthorizedAccessException||e is InvalidDataException)
                    {if(CardId==id){Status="On-device analysis";CanRetry=true;}}
                } finally {running.Remove(id);}
            }
        }
        public void Dispose()
        {
            foreach(var request in running.Values){request.Abort();request.Dispose();}
            running.Clear();
        }
    }
}
