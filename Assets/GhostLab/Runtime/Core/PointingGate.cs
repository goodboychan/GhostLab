using System;

namespace GhostLab
{
    // Stabilizes gesture classification only. Missing tracking, an open hand and a pinch
    // cancel immediately; no stale fingertip position is ever used to complete a press.
    public sealed class PointingGate
    {
        public const double EntrySeconds = .045, GraceSeconds = .12;
        public bool Active { get; private set; }
        double entering, outside;

        public bool Sample(bool tracked, bool pinched, double index, double middle, double ring,
            double thumbGap, double delta)
        {
            if (!tracked || pinched || !Finite(index) || !Finite(middle) || !Finite(ring) ||
                !Finite(thumbGap) || !Finite(delta) || delta < 0 || delta > GraceSeconds ||
                index < 1.4 || middle < 0 || ring < 0 || middle > 1.8 || ring > 1.8 || thumbGap <= .033)
            { Reset(); return false; }

            if (!Active)
            {
                bool intent = index >= 1.6 && middle <= 1.55 && ring <= 1.55 && thumbGap >= .04;
                entering = intent ? entering + delta : 0;
                Active = entering + 1e-9 >= EntrySeconds;
                outside = 0;
            }
            else
            {
                // A looser exit threshold avoids flicker at the entry boundary. Brief near-boundary
                // excursions are allowed only while all required joints remain valid and tracked.
                bool held = index >= 1.5 && middle <= 1.65 && ring <= 1.65 && thumbGap >= .035;
                outside = held ? 0 : outside + delta;
                if (outside + 1e-9 >= GraceSeconds) Reset();
            }
            return Active;
        }

        public void Reset() { Active = false; entering = outside = 0; }
        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
