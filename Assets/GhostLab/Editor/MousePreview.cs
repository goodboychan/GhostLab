using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GhostLab.Editor
{
    [InitializeOnLoad]
    public static class MousePreview
    {
        const int PreviewHand=1;
        static bool dragging;
        static MousePreview() { EditorApplication.update += Update; }
        static void Update()
        {
            if (!EditorApplication.isPlaying || Mouse.current == null) { dragging=false;return; }
            var app = Object.FindFirstObjectByType<GhostLabApp>();
            if (app == null || app.Model == null || app.hands.AnyHandTracked){dragging=false;return;}
            var mouse = Mouse.current;
            Ray ray = app.headCamera.ScreenPointToRay(mouse.position.ReadValue());
            var edge = mouse.leftButton.wasPressedThisFrame ? GripGate.Edge.Press :
                mouse.leftButton.wasReleasedThisFrame ? GripGate.Edge.Release : GripGate.Edge.None;
            Dispatch(app,ray,mouse.leftButton.isPressed,edge);
        }
        static void Dispatch(GhostLabApp app,Ray ray,bool held,GripGate.Edge edge)
        {
            float nearest=float.PositiveInfinity;
            Vector3 world=default;
            foreach (var button in app.view.Buttons)
            {
                if (dragging || !button.Enabled) continue;
                var plane = new Plane(-app.view.Table.forward,button.Surface.position);
                if (!plane.Raycast(ray,out float t) || t>=nearest) continue;
                Vector3 p = ray.GetPoint(t);
                if (app.view.Hit(p) == button.Id){nearest=t;world=p;}
            }
            if (float.IsPositiveInfinity(nearest))
            {
                var plane = new Plane(-app.view.Table.forward,app.Model.IsRecorded ? app.view.SeekHandle.position : app.view.Handle.position);
                if(!plane.Raycast(ray,out float t)){app.OnHandInput(PreviewHand,false,false,default,GripGate.Edge.Cancel);dragging=false;return;}
                world=ray.GetPoint(t);
            }
            if(edge==GripGate.Edge.Press){string target=app.view.Hit(world);dragging=target=="Seek" || target=="Height";}
            app.OnHandInput(PreviewHand,true,held,world,edge);
            if(edge==GripGate.Edge.Release)dragging=false;
        }
    }
}
