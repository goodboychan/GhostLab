using NUnit.Framework;

namespace GhostLab.Tests
{
    public sealed class PointingGateTests
    {
        static bool Pose(PointingGate gate,double index=1.8,double middle=1.3,double ring=1.3,
            double gap=.06,double dt=.015,bool tracked=true,bool pinched=false) =>
            gate.Sample(tracked,pinched,index,middle,ring,gap,dt);
        static void Ready(PointingGate gate)
        { for(int i=0;i<3;i++)Pose(gate);Assert.That(gate.Active,Is.True); }

        [Test] public void ATransientPoseCannotStartAPush()
        {
            var gate=new PointingGate();
            Assert.That(Pose(gate),Is.False);
            Assert.That(Pose(gate),Is.False);
            Assert.That(Pose(gate,middle:1.7),Is.False);
            Assert.That(Pose(gate),Is.False);
            Assert.That(Pose(gate),Is.False);
            Assert.That(Pose(gate),Is.True);
        }
        [Test] public void EntryBoundaryJitterDoesNotCancelAnIntentionalPush()
        {
            var gate=new PointingGate();Ready(gate);
            for(int i=0;i<60;i++)
                Assert.That(Pose(gate,index:1.52,middle:i%2==0?1.54:1.62,ring:1.61,gap:.038),Is.True);
        }
        [Test] public void BriefTrackedExcursionRecoversButSustainedPoseLossCancels()
        {
            var gate=new PointingGate();Ready(gate);
            for(int i=0;i<7;i++)Assert.That(Pose(gate,middle:1.72),Is.True);
            Assert.That(Pose(gate),Is.True,"105 ms of marginal curl should not drop a push");
            for(int i=0;i<7;i++)Assert.That(Pose(gate,ring:1.72),Is.True);
            Assert.That(Pose(gate,ring:1.72),Is.False,"A sustained change still ends the pose");
            Assert.That(Pose(gate),Is.False,"A new pose must establish intent again");
        }
        [TestCase(false,false,1.8,1.3,1.3,.06,.015)]
        [TestCase(true,true,1.8,1.3,1.3,.06,.015)]
        [TestCase(true,false,1.8,1.3,1.3,.033,.015)]
        [TestCase(true,false,1.2,1.3,1.3,.06,.015)]
        [TestCase(true,false,1.8,1.9,1.9,.06,.015)]
        [TestCase(true,false,1.8,-1,1.3,.06,.015)]
        [TestCase(true,false,1.8,1.3,-1,.06,.015)]
        [TestCase(true,false,double.NaN,1.3,1.3,.06,.015)]
        [TestCase(true,false,1.8,double.PositiveInfinity,1.3,.06,.015)]
        [TestCase(true,false,1.8,1.3,1.3,.06,.3)]
        public void TrackingPinchOpenHandOrInvalidSamplesCancelImmediately(bool tracked,bool pinched,
            double index,double middle,double ring,double gap,double dt)
        {
            var gate=new PointingGate();Ready(gate);
            Assert.That(Pose(gate,index,middle,ring,gap,dt,tracked,pinched),Is.False);
            Assert.That(Pose(gate),Is.False);
        }
        [Test] public void AnOpenHandNeverArmsEvenAfterWaiting()
        {
            var gate=new PointingGate();
            for(int i=0;i<100;i++)Assert.That(Pose(gate,middle:1.9,ring:1.9),Is.False);
        }
        [Test] public void ResetRequiresFreshIntent()
        { var gate=new PointingGate();Ready(gate);gate.Reset();Assert.That(Pose(gate),Is.False); }
    }
}
