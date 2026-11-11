using System;
using UnityEngine;

namespace GhostLab
{
    sealed class ReplayFrameTiming
    {
        readonly float[] intervals=new float[512];
        int count;
        double last,seconds;
        public void Frame(bool playing)
        {
            double now=Time.realtimeSinceStartupAsDouble;
            if (!playing) { if (last>0) Flush(); last=0; return; }
            if (last>0)
            {
                double dt=now-last;
                intervals[count++]=(float)(dt*1000); seconds+=dt;
                if (count==intervals.Length || seconds>=5) Flush();
            }
            last=now;
        }
        void Flush()
        {
            if (count>0 && seconds>=1)
            {
                Array.Sort(intervals,0,count);
                Debug.Log($"GhostLab replay frame intervals n={count} sec={seconds:F2} meanMs={1000*seconds/count:F2} p95Ms={intervals[(int)Math.Ceiling(.95*count)-1]:F2}");
            }
            count=0; seconds=0;
        }
    }
}
