using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GhostLab.Editor
{
    [InitializeOnLoad]
    public static class MousePreview
    {
        static bool selected;
        static MousePreview() { EditorApplication.update += Update; }
        static void Update()
        {
            if (!EditorApplication.isPlaying || Mouse.current == null) { selected = false; return; }
            var app = Object.FindFirstObjectByType<GhostLabApp>();
            if (app == null || app.Model == null) return;
            var mouse = Mouse.current;
            Ray ray = app.headCamera.ScreenPointToRay(mouse.position.ReadValue());
            string hit = null;
            Vector3 world = default;
            foreach (var button in app.view.Buttons)
            {
                if (!button.Enabled) continue;
                var plane = new Plane(-app.view.Table.forward,button.Surface.position);
                if (!plane.Raycast(ray,out float t)) continue;
                Vector3 p = ray.GetPoint(t);
                if (app.view.Hit(p) == button.Id) { hit = button.Id; world = p; break; }
            }
            if (hit == null || selected)
            {
                var plane = new Plane(-app.view.Table.forward,app.Model.IsRecorded ? app.view.SeekHandle.position : app.view.Handle.position);
                if (plane.Raycast(ray,out float t)) world = ray.GetPoint(t);
            }
            var edge = mouse.leftButton.wasPressedThisFrame ? GripGate.Edge.Press :
                mouse.leftButton.wasReleasedThisFrame ? GripGate.Edge.Release : GripGate.Edge.None;
            if (edge == GripGate.Edge.Press) selected = true;
            app.OnHandInput(2,true,mouse.leftButton.isPressed,world,edge);
            if (edge == GripGate.Edge.Release) selected = false;
        }
    }
}
