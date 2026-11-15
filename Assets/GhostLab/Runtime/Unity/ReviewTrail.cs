using System;
using System.Collections.Generic;
using UnityEngine;

namespace GhostLab
{
    // All positions are in the measured robot's base space. Gaps have separate renderers.
    sealed class ReviewTrail
    {
        sealed class Span
        {
            public int first, last;
            public LineRenderer full, after, selection;
            public Vector3[] points;
        }
        readonly WorkbenchView view;
        readonly RecordedRobotView robot;
        readonly Transform root, cursor;
        readonly Material lineMaterial, selectedMaterial;
        Material strokeMaterial;
        DemoStroke demoStroke;
        readonly List<Span> spans=new List<Span>();
        RecordedPlayback source;
        RecordedPose lastPose;
        double drawnStart=-1, drawnEnd=-1;
        public ReviewTrail(WorkbenchView view,RecordedRobotView robot)
        {
            this.view=view; this.robot=robot;
            root=new GameObject("FK tip trail").transform; root.SetParent(view.Table,false);
            // The full path stays a quiet context trace; only the selected span is bright and thick.
            lineMaterial=view.MakeMaterial(new Color(.26f,.34f,.33f));
            selectedMaterial=view.MakeMaterial(new Color(.24f,.92f,.78f));
            selectedMaterial.renderQueue=lineMaterial.renderQueue+1;
            cursor=view.Solid("Recorded tip cursor",PrimitiveType.Sphere,root,Vector3.zero,Vector3.one*.014f,
                view.MakeMaterial(new Color(.68f,.97f,.88f)));
            root.gameObject.SetActive(false);
        }
        public void Hide() => root.gameObject.SetActive(false);
        public void Dispose() { demoStroke?.Dispose();demoStroke=null; }
        public void Present(RecordedPlayback playback,RecordedPose pose)
        {
            root.gameObject.SetActive(true);
            root.localPosition=robot.Root.localPosition; root.localRotation=robot.Root.localRotation;
            if (source!=playback) Build(playback);
            bool focused=source.Moment!=RecordedPlayback.MomentPhase.None;
            double start=focused?source.MomentStart:source.RangeStart, end=focused?source.MomentEnd:source.RangeEnd;
            bool rangeChanged=drawnStart!=start || drawnEnd!=end || drawnSelection!=(focused||source.HasRange);
            if (rangeChanged) DrawSelection(start,end,focused||source.HasRange);
            if (pose!=lastPose || rangeChanged)
            {
                cursor.gameObject.SetActive(pose.MeasuredValid);
                if (pose.MeasuredValid) cursor.localPosition=robot.TipFromJoints(pose.MeasuredRadians);
                demoStroke?.Present(source,pose.TimeSeconds);
                lastPose=pose;
            }
        }
        void Build(RecordedPlayback playback)
        {
            foreach (var span in spans)
            {
                span.full.gameObject.SetActive(false); span.after.gameObject.SetActive(false); span.selection.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(span.full.gameObject); UnityEngine.Object.Destroy(span.after.gameObject);
                UnityEngine.Object.Destroy(span.selection.gameObject);
            }
            Dispose();
            spans.Clear(); source=playback; lastPose=null; drawnStart=drawnEnd=-1;
            if(source.RunId==GhostLabApp.MetaLoopId)
            {
                var outline=new Vector3[source.Count];var times=new float[source.Count];
                for(int i=0;i<outline.Length;i++)
                {
                    double t=source.SampleTime(i);times[i]=(float)(t/source.Duration);
                    outline[i]=robot.TipFromJoints(source.EvaluateAt(t).MeasuredRadians);
                }
                if(!strokeMaterial) strokeMaterial=view.MakeMaterial(new Color(.22f,.37f,.50f),shader:Resources.Load<Shader>("SO101/DemoStroke"));
                demoStroke=new DemoStroke(root,outline,times,strokeMaterial);
                return;
            }
            var points=new List<Vector3>(); int first=0;
            for (int i=0;i<source.Count;i++)
            {
                var pose=source.EvaluateAt(source.SampleTime(i));
                if (!pose.MeasuredValid || source.StartsNewSpan(i)) { AddSpan(first,points); points.Clear(); }
                if (!pose.MeasuredValid) continue;
                if (points.Count==0) first=i;
                points.Add(robot.TipFromJoints(pose.MeasuredRadians));
            }
            AddSpan(first,points);
        }
        void AddSpan(int first,List<Vector3> points)
        {
            if (points.Count<2) return;
            var span=new Span { first=first,last=first+points.Count-1, points=points.ToArray(),
                full=view.Line("Measured path span",root,lineMaterial,.003f),
                after=view.Line("Measured path span after selection",root,lineMaterial,.003f),
                selection=view.Line("Selected path span",root,selectedMaterial,.0055f) };
            span.full.numCornerVertices=1; span.after.numCornerVertices=1; span.selection.numCornerVertices=1;
            // Square ends let the context trace meet the selection without overlapping it.
            span.full.numCapVertices=0; span.after.numCapVertices=0;
            SetLine(span.full,span.points); span.after.gameObject.SetActive(false);
            spans.Add(span);
        }
        static void SetLine(LineRenderer line,IList<Vector3> points)
        {
            bool show=points.Count>=2;
            line.gameObject.SetActive(show);
            if (!show) return;
            line.positionCount=points.Count;
            for (int i=0;i<points.Count;i++) line.SetPosition(i,points[i]);
        }
        bool drawnSelection;
        // Coincident full and selected ribbons depth-fight into dark dashes on Quest, so the
        // full path is drawn only before and after the selection. The path data is unchanged.
        void DrawSelection(double start,double end,bool selected)
        {
            drawnStart=start;drawnEnd=end;drawnSelection=selected;
            foreach (var span in spans)
            {
                double lo=Math.Max(drawnStart,source.SampleTime(span.first));
                double hi=Math.Min(drawnEnd,source.SampleTime(span.last));
                bool show=selected && hi>lo;
                span.selection.gameObject.SetActive(show);
                if (!show)
                {
                    SetLine(span.full,span.points); span.after.gameObject.SetActive(false);
                    continue;
                }
                Vector3 loTip=robot.TipFromJoints(source.EvaluateAt(lo).MeasuredRadians);
                Vector3 hiTip=robot.TipFromJoints(source.EvaluateAt(hi).MeasuredRadians);
                var before=new List<Vector3>(); var vertices=new List<Vector3> {loTip}; var later=new List<Vector3> {hiTip};
                for(int i=span.first;i<=span.last;i++)
                {
                    double t=source.SampleTime(i); Vector3 p=span.points[i-span.first];
                    if (t<lo) before.Add(p); else if (t<hi) { if (t>lo) vertices.Add(p); } else if (t>hi) later.Add(p);
                }
                before.Add(loTip); vertices.Add(hiTip);
                SetLine(span.selection,vertices); SetLine(span.full,before); SetLine(span.after,later);
            }
        }
    }
}
