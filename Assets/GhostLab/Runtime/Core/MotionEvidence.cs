using System;
using System.Collections.Generic;
using System.Globalization;

namespace GhostLab
{
    [Serializable] public sealed class MotionFact
    {
        public string id, joint, kind;
        public double time, from, value, to;
    }

    [Serializable] public sealed class MotionLine
    {
        public string eventId, sentence;
    }

    // All anchors use the original clip clock. Each observation is confined to one valid span.
    public static class MotionEvidence
    {
        static readonly string[] Joints={"base","shoulder","elbow","wrist","roll","gripper"};
        static readonly string[] Labels={"Base rotation","Shoulder","Elbow","Wrist bend","Wrist roll","Gripper"};
        public static string JointLabel(MotionFact fact)=>Labels[Array.IndexOf(Joints,fact.joint)];
        public static string EventLabel(MotionFact fact,bool compact=false)=>(compact && fact.joint=="base"?"Base":JointLabel(fact))+" "+(fact.kind switch {
            "turn_low" or "turn_high"=>"reversal","peak"=>"peak","trough"=>"minimum",
            "rise"=>"increase","fall"=>"decrease","hold"=>"hold",_=>"reading"});
        public static string Description(MotionFact fact)
        {
            string number=fact.value.ToString("0.#",CultureInfo.InvariantCulture).Replace('-','−');
            string value=number+(fact.joint=="gripper"?"% open":"°");
            return fact.kind switch {
                "turn_low" or "turn_high"=>"Reverses direction at "+value+".",
                "peak"=>(fact.joint=="gripper"?"Opening":"Angle")+" peaks at "+value+".",
                "trough"=>"Reaches a local minimum of "+value+".",
                "rise"=>"Increases to "+value+".",
                "fall"=>"Decreases to "+value+".",
                "hold"=>(fact.from==fact.to?"Stays at ":"Stays near ")+value+".",
                _=>"Reads "+value+"."};
        }
        // Older cached prose keeps its selected observation and original timestamp.
        public static string CardBody(MotionFact fact,string sentence)
        {
            string body=Description(fact);
            string alternative=body.Replace("Reverses direction","Changes direction").Replace("Stays near","Remains near")
                .Replace("Stays at","Remains at").Replace("Increases to","Rises to").Replace("Decreases to","Falls to");
            string expanded=JointLabel(fact)+" "+char.ToLowerInvariant(alternative[0])+alternative.Substring(1);
            string normalized=sentence?.Replace(" degrees","°").Replace(" percent open","% open").Replace('-','−');
            return string.Equals(normalized,expanded,StringComparison.OrdinalIgnoreCase)?alternative:body;
        }
        struct Reading { public double time,value; }
        sealed class Candidate { public MotionFact fact; public double score; public bool legacyOnly; }

        static List<Candidate> Candidates(RecordedPlayback source,double start,double end)
        {
            if(!Point.Finite(start)||!Point.Finite(end)||start<0||end<=start||end>source.Duration)
                throw new ArgumentOutOfRangeException(nameof(start));
            var all=new List<Candidate>();
            var spans=new List<Reading>[Joints.Length];
            for(int j=0;j<spans.Length;j++) spans[j]=new List<Reading>();
            void Flush(int j)
            {
                if(spans[j].Count==0)return;
                Describe(j,spans[j],all);spans[j].Clear();
            }
            void Take(RecordedPose pose)
            {
                for(int j=0;j<spans.Length;j++)
                {
                    double? v=pose.MeasuredValid?(j==5?pose.MeasuredGripperPercent:pose.MeasuredRadians[j]*180/Math.PI):(double?)null;
                    if(!v.HasValue){Flush(j);continue;}
                    spans[j].Add(new Reading{time=pose.TimeSeconds,value=v.Value});
                }
            }
            // Include valid interpolated boundaries even when a user marks a sub-sample interval.
            Take(source.EvaluateAt(start));
            for(int i=0;i<source.Count;i++)
            {
                double t=source.SampleTime(i);
                if(t<=start)continue;
                if(t>end)break;
                if(source.StartsNewSpan(i))for(int j=0;j<spans.Length;j++)Flush(j);
                Take(source.EvaluateAt(t));
            }
            var last=source.EvaluateAt(end);
            if(last.LowerSampleIndex!=last.UpperSampleIndex)Take(last);
            for(int j=0;j<spans.Length;j++)Flush(j);
            return all;
        }
        public static MotionFact[] Extract(RecordedPlayback source,double start,double end)
        {
            var all=Candidates(source,start,end);
            all.Sort((a,b)=>{
                int order=b.score.CompareTo(a.score);
                if(order==0)order=a.fact.time.CompareTo(b.fact.time);
                if(order==0)order=string.CompareOrdinal(a.fact.joint,b.fact.joint);
                return order!=0?order:string.CompareOrdinal(a.fact.kind,b.fact.kind);
            });
            var result=new List<MotionFact>();var used=new HashSet<string>();
            foreach(var option in all)
            {
                if(option.legacyOnly)continue;
                if(!used.Add(option.fact.joint))continue;
                var f=option.fact;f.id="e"+result.Count.ToString(CultureInfo.InvariantCulture);
                result.Add(f);if(result.Count==4)break;
            }
            return result.ToArray();
        }

        static void Describe(int joint,List<Reading> run,List<Candidate> outList)
        {
            int n=run.Count,lo=0,hi=0;
            for(int i=1;i<n;i++){if(run[i].value<run[lo].value)lo=i;if(run[i].value>run[hi].value)hi=i;}
            double span=run[hi].value-run[lo].value,seconds=run[n-1].time-run[0].time;
            void Add(string kind,int moment,double from,double to,double score,bool legacyOnly=false)
            {
                outList.Add(new Candidate{score=score,legacyOnly=legacyOnly,fact=new MotionFact{joint=Joints[joint],kind=kind,time=run[moment].time,
                    from=Math.Round(from,1),value=Math.Round(run[moment].value,1),to=Math.Round(to,1)}});
            }
            // Keep the old extrema as validation candidates for existing saved notes.
            // New notes rank every local turning point, including interior reversals.
            foreach(int peak in new[]{lo,hi})
            {
                if(peak==0 || peak==n-1)continue;
                bool low=peak==lo;double a=run[peak].value,b=a;
                for(int i=0;i<peak;i++)a=low?Math.Max(a,run[i].value):Math.Min(a,run[i].value);
                for(int i=peak+1;i<n;i++)b=low?Math.Max(b,run[i].value):Math.Min(b,run[i].value);
                double change=Math.Min(Math.Abs(a-run[peak].value),Math.Abs(b-run[peak].value));
                if(change>=8)Add(low?"turn_low":"turn_high",peak,a,b,150+Math.Min(change,90),true);
                else if(change>=2)Add(low?"trough":"peak",peak,a,b,132+change*.5,true);
            }
            for(int peak=1;peak<n-1;peak++)
            {
                double value=run[peak].value;
                if(value==run[peak-1].value)continue;
                int after=peak+1;
                while(after<n && run[after].value==value)after++;
                if(after==n)break;
                bool low=value<run[peak-1].value && value<run[after].value;
                bool high=value>run[peak-1].value && value>run[after].value;
                if(!low && !high)continue;
                double before=value,beyond=value;
                // Stop at a more extreme point. Tiny tracking fluctuations do not
                // truncate the excursion, but a separate larger peak does.
                for(int i=peak-1;i>=0;i--)
                {
                    if(low?run[i].value<value:run[i].value>value)break;
                    before=low?Math.Max(before,run[i].value):Math.Min(before,run[i].value);
                }
                for(int i=after;i<n;i++)
                {
                    if(low?run[i].value<value:run[i].value>value)break;
                    beyond=low?Math.Max(beyond,run[i].value):Math.Min(beyond,run[i].value);
                }
                double change=Math.Min(Math.Abs(before-value),Math.Abs(beyond-value));
                if(change+1e-9>=8)Add(low?"turn_low":"turn_high",peak,before,beyond,150+Math.Min(change,90));
                else if(change+1e-9>=2)Add(low?"trough":"peak",peak,before,beyond,132+change*.5);
            }
            if(span>=3)
            {
                int first=Math.Min(lo,hi),last=Math.Max(lo,hi);
                Add(lo<hi?"rise":"fall",last,run[first].value,run[last].value,45+Math.Min(span,85));
            }
            else if(seconds>=.45 && span<=1.5)
                Add("hold",n-1,run[lo].value,run[hi].value,(joint==5?138:22)+Math.Min(seconds,7));
            else Add("sample",0,run[0].value,run[0].value,(joint==2?2:1));
        }

        public static MotionLine[] Local(MotionFact[] facts)
        {
            var lines=new List<MotionLine>();
            for(int i=0;i<Math.Min(2,facts.Length);i++)
            {
                MotionFact f=facts[i];string description=Description(f);
                string text=JointLabel(f)+" "+char.ToLowerInvariant(description[0])+description.Substring(1);
                lines.Add(new MotionLine{eventId=f.id,sentence=text});
            }
            return lines.ToArray();
        }

        public static bool ValidLines(MotionFact[] facts,MotionLine[] lines)
        {
            if(lines==null||lines.Length<1||lines.Length>2)return false;
            var ids=new HashSet<string>();
            foreach(var l in lines)
            {
                if(l==null || !ids.Add(l.eventId) || !Array.Exists(facts,f=>f.id==l.eventId) ||
                    string.IsNullOrWhiteSpace(l.sentence) || l.sentence.Length>92 ||
                    l.sentence.IndexOfAny(new[]{'<','>','\n','\r'})>=0)return false;
            }
            return true;
        }
        public static bool MatchesPose(RecordedPlayback source,MotionFact fact,double start,double end)
        {
            if(fact==null || !Point.Finite(fact.time) || fact.time<start || fact.time>end || !Point.Finite(fact.value))return false;
            int index=Array.IndexOf(Joints,fact.joint);
            if(index<0)return false;
            var pose=source.EvaluateAt(fact.time);
            if(!pose.MeasuredValid)return false;
            double? v=index==5?pose.MeasuredGripperPercent:pose.MeasuredRadians[index]*180/Math.PI;
            return v.HasValue && Math.Abs(v.Value-fact.value)<=.051;
        }
        public static bool SameFacts(MotionFact[] left,MotionFact[] right)
        {
            if(left==null || right==null || left.Length!=right.Length)return false;
            for(int i=0;i<left.Length;i++)
            {
                var a=left[i];var b=right[i];
                if(a==null || b==null || a.id!=b.id || a.joint!=b.joint || a.kind!=b.kind || !(Math.Abs(a.time-b.time)<=1e-6) ||
                    a.from!=b.from || a.value!=b.value || a.to!=b.to)return false;
            }
            return true;
        }
        static bool SameObservation(MotionFact a,MotionFact b)=>a.joint==b.joint && a.kind==b.kind &&
            Math.Abs(a.time-b.time)<=1e-6 && a.from==b.from && a.value==b.value && a.to==b.to;
        public static bool SupportsObservation(RecordedPlayback source,double start,double end,MotionFact fact)=>
            MatchesPose(source,fact,start,end) && Candidates(source,start,end).Exists(c=>SameObservation(c.fact,fact));
        public static bool KnownJoint(string joint)=>Array.IndexOf(Joints,joint)>=0;
        public static bool SupportsStoredFacts(RecordedPlayback source,double start,double end,MotionFact[] saved,MotionFact[] current)
        {
            if(saved==null || saved.Length<1 || saved.Length>4)return false;
            if(SameFacts(saved,current))return true;
            // A newer ranker may prefer a different joint. Validate an old observation against all candidates.
            var candidates=Candidates(source,start,end);
            var joints=new HashSet<string>();
            for(int i=0;i<saved.Length;i++)
            {
                var f=saved[i];
                if(f==null || f.id!="e"+i.ToString(CultureInfo.InvariantCulture) || !joints.Add(f.joint))return false;
                if(!candidates.Exists(c=>SameObservation(c.fact,f)))return false;
            }
            return true;
        }
    }
}
