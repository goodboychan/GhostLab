using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace GhostLab
{
    // Meta's camera subsystem owns the compositor underlay. Robot telemetry is independent.
    sealed class LiveRoomView
    {
        readonly Camera camera;
        readonly Color vrBackground;
        ARCameraManager manager;
        bool requested;
        float nextProbe;
        public string Status { get; private set; } = "Off";

        public LiveRoomView(Camera camera)
        {
            this.camera = camera;
            vrBackground = camera.backgroundColor;
            manager = camera.GetComponent<ARCameraManager>();
        }

        public void Update(bool showRoom)
        {
            if (!showRoom)
            {
                if (!requested) return;
                requested = false;
                if (manager) manager.enabled = false;
                if (camera) camera.backgroundColor = vrBackground;
                SetStatus("Off");
                return;
            }

            if (!requested) nextProbe = 0;
            requested = true;
            if ((!manager || !manager.enabled) && Time.unscaledTime >= nextProbe)
            {
                nextProbe = Time.unscaledTime + 1;
                var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
                if (loader?.GetLoadedSubsystem<XRCameraSubsystem>() == null ||
                    !OpenXRRuntime.IsExtensionEnabled("XR_FB_passthrough"))
                {
                    camera.backgroundColor = vrBackground;
                    SetStatus("Room view unavailable");
                    return;
                }
                if (!manager) manager = camera.gameObject.AddComponent<ARCameraManager>();
                else manager.enabled = true;
            }
            if (!manager || !manager.enabled) return;
            bool running = manager.subsystem != null && manager.subsystem.running;
            camera.backgroundColor = running ? Color.clear : vrBackground;
            SetStatus(running ? "Passthrough" : "Starting room view");
        }

        void SetStatus(string value)
        {
            if (Status == value) return;
            Status = value;
            Debug.Log("GhostLab room view " + value);
        }
    }
}
