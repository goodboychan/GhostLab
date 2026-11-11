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
        public Transform trackingSpace;
        public WorkbenchView view;
        public bool AnyHandTracked { get; private set; }
        readonly GripGate[] gates = { new GripGate(), new GripGate() };
        readonly bool[] pinch = new bool[2];
        readonly bool[] valid = new bool[2];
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
                var edge = gates[hand].Sample(false,false,0);
                Input?.Invoke(hand,false,false,default,edge);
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
            Vector3 position = default;
            if (tracked)
            {
                hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out UnityEngine.Pose indexTip);
                hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out UnityEngine.Pose thumbTip);
                float distance = Vector3.Distance(indexTip.position,thumbTip.position);
                position = trackingSpace.TransformPoint((indexTip.position+thumbTip.position)*.5f);
                tracked = Finite(position) && distance < .20f;
                pinch[index] = distance < (pinch[index] ? .033f : .022f);
                tips[index].position = position;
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
            bool previouslyTracked=valid[index];
            if (previouslyTracked != tracked) Debug.Log("GhostLab hand "+index+(tracked ? " tracked" : " tracking lost"));
            valid[index] = tracked; lastData[index] = Time.unscaledTime;
            ShowHand(index,tracked);
            GripGate.Edge edge = gates[index].Sample(tracked,pinch[index],Time.unscaledDeltaTime);
            if(tracked || previouslyTracked)Input?.Invoke(index,tracked,pinch[index],position,edge);
            if(tracked)
            {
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
        }
    }
}
