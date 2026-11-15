using TMPro;
using UnityEngine;

namespace GhostLab
{
    // Two fingertip strokes meet and part next to the timestamp rows.
    internal sealed class PinchGuide
    {
        readonly Transform root;
        readonly TextMeshPro caption;
        readonly LineRenderer index,thumb;
        public PinchGuide(WorkbenchView view,Material background)
        {
            root=new GameObject("Timestamp pinch guide").transform;
            root.SetParent(view.Table,false);root.localPosition=new Vector3(.239f,.322f,-.085f);
            view.Solid("Guide backing",PrimitiveType.Cube,root,Vector3.zero,new Vector3(.302f,.058f,.010f),background);
            caption=view.Text("Gesture instruction",root,new Vector3(.025f,0,-.009f),.238f,.050f,15,TextAlignmentOptions.MidlineLeft);
            caption.enableAutoSizing=true;caption.fontSizeMin=12;caption.fontSizeMax=15;
            var mint=view.MakeMaterial(new Color(.52f,.89f,.75f));
            index=view.Line("Index fingertip",root,mint,.0038f);thumb=view.Line("Thumb tip",root,mint,.0038f);
            index.positionCount=thumb.positionCount=4;
            index.numCapVertices=thumb.numCapVertices=3;
            var palm=view.Line("Palm outline",root,mint,.0025f);
            var outline=new[]{new Vector3(-.139f,.005f,-.010f),new Vector3(-.145f,.001f,-.010f),
                new Vector3(-.147f,-.012f,-.010f),new Vector3(-.142f,-.020f,-.010f),new Vector3(-.133f,-.016f,-.010f)};
            palm.positionCount=outline.Length;palm.SetPositions(outline);
            index.SetPosition(0,outline[0]);thumb.SetPosition(0,outline[4]);
            index.SetPosition(1,new Vector3(-.135f,.016f,-.010f));thumb.SetPosition(1,new Vector3(-.130f,-.013f,-.010f));
            Hide();
        }
        public void Show(string instruction,bool holding,bool pushing=false)
        {
            if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
            if(caption.text!=instruction)caption.text=instruction;
            if(pushing)
            {
                float reach=holding?0:.005f*Mathf.PingPong(Time.unscaledTime,1);
                index.SetPosition(2,new Vector3(-.120f,.016f,-.010f));
                index.SetPosition(3,new Vector3(-.102f+reach,.016f,-.010f));
                thumb.SetPosition(2,new Vector3(-.124f,-.011f,-.010f));
                thumb.SetPosition(3,new Vector3(-.126f,-.003f,-.010f));
                return;
            }
            float open=holding?1:Mathf.SmoothStep(0,1,Mathf.PingPong(Time.unscaledTime*.95f,1));
            float spread=.001f+.012f*open;
            index.SetPosition(2,new Vector3(-.120f,.012f+spread*.45f,-.010f));
            thumb.SetPosition(2,new Vector3(-.120f,-.005f-spread*.7f,-.010f));
            index.SetPosition(3,new Vector3(-.106f,spread,-.010f));thumb.SetPosition(3,new Vector3(-.106f,-spread,-.010f));
        }
        public void Hide(){if(root.gameObject.activeSelf)root.gameObject.SetActive(false);}
    }
}
