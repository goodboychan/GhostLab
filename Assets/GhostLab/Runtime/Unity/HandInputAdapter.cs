using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace GhostLab
{
    // SDK boundary. No robot, undo, persistence or playback state is owned here.
    public sealed class HandInputAdapter : MonoBehaviour
    {
        public Action<int, bool, bool, Vector3, GripGate.Edge> Input;
        // Index fingertip in world space, for pressing buttons directly with a finger. The flag is true only
        // while the tracked hand has a stabilized pointing pose. A pinch or lost tracking cancels it.
        public Action<int, bool, Vector3> Poke;
        static float Reach(XRHand hand, XRHandJointID tip, XRHandJointID knuckle, Vector3 wrist)
        {
            if (!hand.GetJoint(tip).TryGetPose(out UnityEngine.Pose t) || !hand.GetJoint(knuckle).TryGetPose(out UnityEngine.Pose k) ||
                !Finite(t.position) || !Finite(k.position)) return -1;
            float knuckleDistance = Vector3.Distance(k.position,wrist);
            return knuckleDistance > 1e-4f ? Vector3.Distance(t.position,wrist)/knuckleDistance : -1;
        }
        bool Pointing(int handIndex, XRHand hand, float thumbGap)
        {
            if (!hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out UnityEngine.Pose wrist) || !Finite(wrist.position))
            { pointingGates[handIndex].Reset(); return false; }
            float index = Reach(hand,XRHandJointID.IndexTip,XRHandJointID.IndexProximal,wrist.position);
            float middle = Reach(hand,XRHandJointID.MiddleTip,XRHandJointID.MiddleProximal,wrist.position);
            float ring = Reach(hand,XRHandJointID.RingTip,XRHandJointID.RingProximal,wrist.position);
            bool result = pointingGates[handIndex].Sample(true,pinch[handIndex],index,middle,ring,thumbGap,Time.unscaledDeltaTime);
            if (result != wasPointing[handIndex])
                Debug.Log($"GhostLab hand {handIndex} push {(result ? "ready" : "off")} index={index:F2} middle={middle:F2} ring={ring:F2} gap={thumbGap:F3}");
            wasPointing[handIndex] = result;
            return result;
        }
        public Transform trackingSpace;
        public WorkbenchView view;
        public bool AnyHandTracked { get; private set; }
        readonly GripGate[] gates = { new GripGate(), new GripGate() };
        readonly PointingGate[] pointingGates = { new PointingGate(), new PointingGate() };
        readonly bool[] pinch = new bool[2];
        readonly bool[] valid = new bool[2];
        readonly bool[] wasPointing = new bool[2];
        readonly float[] lastData = new float[2];
        readonly List<XRHandSubsystem> systems = new List<XRHandSubsystem>();
        XRHandSubsystem subsystem;
        LineRenderer[][] fingers;
        Transform[] tips;
        readonly Renderer[] tipFaces=new Renderer[2];
        Material neutralCursor,readyCursor,heldCursor;
        static readonly XRHandJointID[][] JointChains = {
            new[] { XRHandJointID.Wrist, XRHandJointID.ThumbMetacarpal, XRHandJointID.ThumbProximal, XRHandJointID.ThumbDistal, XRHandJointID.ThumbTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal, XRHandJointID.IndexTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.MiddleTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal, XRHandJointID.RingTip },
            new[] { XRHandJointID.Wrist, XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal, XRHandJointID.LittleTip }
        };
        void Start()
        {
            Material palm = view.MakeMaterial(new Color(.24f,.32f,.32f));
            Material active = view.MakeMaterial(new Color(.64f,.72f,.69f));
            neutralCursor=view.MakeMaterial(new Color(.94f,.94f,.84f));
            readyCursor=view.MakeMaterial(new Color(.30f,.90f,.72f));
            heldCursor=view.MakeMaterial(new Color(1f,.85f,.36f));
            fingers = new LineRenderer[2][]; tips = new Transform[2];
            for (int hand = 0; hand < 2; hand++)
            {
                fingers[hand] = new LineRenderer[5];
                for (int finger = 0; finger < 5; finger++)
                    fingers[hand][finger] = view.Line("Tracked hand finger",trackingSpace,finger<2?active:palm,finger<2?.0028f:.0014f);
                tips[hand] = view.Solid("Pinch cursor",PrimitiveType.Sphere,trackingSpace,default,Vector3.one*.009f,neutralCursor);
                tipFaces[hand]=tips[hand].GetComponent<Renderer>();
                ShowHand(hand,false);
            }
        }
        void Update()
        {
            if (subsystem == null || !subsystem.running)
            {
                if (subsystem != null) subsystem.updatedHands -= OnHands;
                SubsystemManager.GetSubsystems(systems);
                subsystem = systems.Find(system => system.running);
                if (subsystem != null) subsystem.updatedHands += OnHands;
            }
            for (int hand = 0; hand < 2; hand++)
            {
                if (!valid[hand] || Time.unscaledTime-lastData[hand] <= .12f) continue;
                Debug.Log("GhostLab hand "+hand+" tracking lost (timeout)");
                valid[hand] = false;
                pinch[hand] = false; pointingGates[hand].Reset(); wasPointing[hand] = false;
                var edge = gates[hand].Sample(false,false,0);
                Input?.Invoke(hand,false,false,default,edge);
                Poke?.Invoke(hand,false,default);
                ShowHand(hand,false);
            }
            AnyHandTracked = valid[0] || valid[1];
        }
        void OnHands(XRHandSubsystem sender, XRHandSubsystem.UpdateSuccessFlags flags, XRHandSubsystem.UpdateType type)
        {
            if (type != XRHandSubsystem.UpdateType.Dynamic || fingers == null) return;
            UpdateHand(0,sender.leftHand,(flags & XRHandSubsystem.UpdateSuccessFlags.LeftHandJoints) != 0);
            UpdateHand(1,sender.rightHand,(flags & XRHandSubsystem.UpdateSuccessFlags.RightHandJoints) != 0);
        }
        void UpdateHand(int index, XRHand hand, bool updated)
        {
            bool tracked = updated && hand.isTracked &&
                hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out _) &&
                hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out _) &&
                hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out _);
            Vector3 position = default, fingertip = default;
            bool pointing = false;
            if (tracked)
            {
                hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out UnityEngine.Pose indexTip);
                hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out UnityEngine.Pose thumbTip);
                float distance = Vector3.Distance(indexTip.position,thumbTip.position);
                position = trackingSpace.TransformPoint((indexTip.position+thumbTip.position)*.5f);
                fingertip = trackingSpace.TransformPoint(indexTip.position);
                tracked = Finite(position) && Finite(fingertip) && distance < .20f;
                pinch[index] = distance < (pinch[index] ? .033f : .022f);
                pointing = tracked && Pointing(index,hand,distance);
                tips[index].localScale=Vector3.one*(pinch[index]?.014f:.009f);
                for (int finger = 0; finger < 5; finger++)
                {
                    var line = fingers[index][finger];
                    line.positionCount=JointChains[finger].Length;
                    for (int joint = 0; joint < JointChains[finger].Length; joint++)
                    {
                        if (!hand.GetJoint(JointChains[finger][joint]).TryGetPose(out UnityEngine.Pose pose) || !Finite(pose.position))
                        { line.positionCount=0; break; }
                        line.SetPosition(joint,pose.position);
                    }
                }
            }
            if (!tracked) { pinch[index] = false; pointingGates[index].Reset(); wasPointing[index] = false; }
            bool previouslyTracked=valid[index];
            if (previouslyTracked != tracked) Debug.Log("GhostLab hand "+index+(tracked ? " tracked" : " tracking lost"));
            valid[index] = tracked; lastData[index] = Time.unscaledTime;
            ShowHand(index,tracked);
            GripGate.Edge edge = gates[index].Sample(tracked,pinch[index],Time.unscaledDeltaTime);
            if(tracked || previouslyTracked)Input?.Invoke(index,tracked,pinch[index],position,edge);
            if(tracked || previouslyTracked)Poke?.Invoke(index,tracked && pointing && Finite(fingertip),fingertip);
            if(tracked)
            {
                // The dot and hover must agree with the actual gesture's contact point.
                tips[index].position = view.UsesPokePointer(index) ? fingertip : position;
                Material color=view.PointerHeld(index)?heldCursor:view.PointerReady(index)?readyCursor:neutralCursor;
                if(tipFaces[index].sharedMaterial!=color)tipFaces[index].sharedMaterial=color;
            }
        }
        void ShowHand(int index, bool visible)
        {
            if (fingers == null) return;
            foreach (var finger in fingers[index]) finger.gameObject.SetActive(visible);
            tips[index].gameObject.SetActive(visible);
        }
        static bool Finite(Vector3 value) => Point.Finite(value.x) && Point.Finite(value.y) && Point.Finite(value.z);
        public void ClearSelection()
        { foreach (GripGate gate in gates) gate.Reset(); }
        void OnDisable()
        {
            if (subsystem != null) subsystem.updatedHands -= OnHands;
            subsystem = null; ClearSelection();
            foreach (PointingGate gate in pointingGates) gate.Reset();
            Array.Clear(wasPointing,0,wasPointing.Length);
        }
    }
}
