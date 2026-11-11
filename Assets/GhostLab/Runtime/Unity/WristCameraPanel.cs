using System;
using System.Net;
using TMPro;
using UnityEngine;

namespace GhostLab
{
    sealed class WristCameraPanel : IDisposable
    {
        readonly Transform root, image;
        readonly TextMeshPro title;
        readonly Texture2D texture;
        readonly IPAddress host;
        readonly int port;
        WristCameraClient client;
        double freshUntil, nextLog;
        int displayed;
        public bool IsOpen => client != null;

        public WristCameraPanel(WorkbenchView view,IPAddress host,int port)
        {
            this.host=host; this.port=port;
            root=new GameObject("Wrist camera panel").transform;
            root.SetParent(view.Table,false);
            var backing=view.MakeMaterial(new Color(.025f,.045f,.06f));
            view.Solid("Wrist panel back",PrimitiveType.Cube,root,Vector3.zero,new Vector3(.265f,.19f,.008f),backing);
            texture=new Texture2D(2,2,TextureFormat.RGB24,false);
            texture.wrapMode=TextureWrapMode.Clamp;
            var screen=view.MakeMaterial(Color.white);
            screen.mainTexture=texture;
            image=view.Solid("Wrist camera image",PrimitiveType.Quad,root,new Vector3(0,-.012f,-.006f),new Vector3(.25f,.15625f,1),screen);
            title=view.Text("Wrist camera status",root,new Vector3(0,.077f,-.009f),.25f,.033f,15,TextAlignmentOptions.Center);
            root.gameObject.SetActive(false);
        }

        public void SetSide(bool modelOnRight) =>
            root.localPosition=new Vector3(modelOnRight ? -.27f : .27f,.28f,.16f);

        public void Open()
        {
            if (IsOpen) return;
            displayed=0; nextLog=freshUntil=0;
            title.text="Wrist camera  /  Starting";
            image.gameObject.SetActive(false); root.gameObject.SetActive(true);
            client=new WristCameraClient(host,port);
            Debug.Log("GhostLab wrist camera opened");
        }

        public void Update()
        {
            if (!IsOpen) return;
            var reply=client.TakeLatest();
            double now=WristCameraClient.Now;
            if (reply != null && reply.State==WristCameraClient.Frame)
            {
                if (reply.FreshUntil>now && ImageConversion.LoadImage(texture,reply.Jpeg,false) &&
                    texture.width==320 && texture.height==200)
                {
                    freshUntil=reply.FreshUntil; displayed++;
                    image.gameObject.SetActive(true); title.text="Wrist camera  /  Live";
                    if (now>=nextLog)
                    {
                        Debug.Log($"GhostLab wrist frame seq={reply.Sequence} displayed={displayed} size={texture.width}x{texture.height}");
                        nextLog=now+5;
                    }
                }
                else HideImage("No recent frame");
            }
            else if (reply != null)
            {
                HideImage(reply.State switch {
                    WristCameraClient.Busy => "Camera in use", WristCameraClient.Unavailable => "Unavailable", _ => "Starting"
                });
            }
            else if (image.gameObject.activeSelf && now>=freshUntil) HideImage("No recent frame");
        }

        void HideImage(string reason)
        {
            image.gameObject.SetActive(false);
            title.text="Wrist camera  /  "+reason;
        }

        public void Close()
        {
            if (!IsOpen) return;
            client.Dispose(); client=null;
            image.gameObject.SetActive(false); root.gameObject.SetActive(false);
            Debug.Log("GhostLab wrist camera closed displayed="+displayed);
        }

        public void Dispose()
        {
            Close();
            UnityEngine.Object.Destroy(texture);
        }
    }
}
