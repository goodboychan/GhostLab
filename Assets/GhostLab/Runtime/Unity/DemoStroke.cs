using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace GhostLab
{
    // One depth-tested tube for both the guide and the ink, viewed from either eye.
    internal sealed class DemoStroke : IDisposable
    {
        readonly GameObject shape;
        readonly Mesh mesh;
        readonly Material material;
        public DemoStroke(Transform parent,Vector3[] samples,float[] times,Material finish)
        {
            material=finish;shape=new GameObject("Meta loop stroke");shape.transform.SetParent(parent,false);
            const int sides=8;
            const float radius=.0027f;
            var vertices=new Vector3[samples.Length*sides];var normals=new Vector3[vertices.Length];
            var uv=new Vector2[vertices.Length];var triangles=new int[(samples.Length-1)*sides*6];
            int index=0;
            for(int i=0;i<samples.Length;i++)
            {
                int prev=i==0?samples.Length-2:i-1,next=i==samples.Length-1?1:i+1;
                var tangent=(samples[next]-samples[prev]).normalized;
                var side=Vector3.Cross(tangent,Vector3.right).normalized;
                var radial=Vector3.Cross(tangent,side).normalized;
                for(int k=0;k<sides;k++)
                {
                    int a=i*sides+k;
                    float angle=k*(Mathf.PI*2/sides);
                    normals[a]=side*Mathf.Cos(angle)+radial*Mathf.Sin(angle);
                    vertices[a]=samples[i]+radius*normals[a];uv[a]=new Vector2(times[i],0);
                    if(i==samples.Length-1) continue;
                    int b=i*sides+(k+1)%sides;
                    triangles[index++]=a;triangles[index++]=b;triangles[index++]=a+sides;
                    triangles[index++]=b;triangles[index++]=b+sides;triangles[index++]=a+sides;
                }
            }
            mesh=new Mesh{name="Continuous simulated tip stroke",vertices=vertices,normals=normals,uv=uv,triangles=triangles};
            mesh.RecalculateBounds();mesh.UploadMeshData(true);
            shape.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=shape.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        public void Present(RecordedPlayback run,double time)
        {
            material.SetFloat("_Progress",(float)(time/run.Duration));
            bool focused=run.Moment!=RecordedPlayback.MomentPhase.None;
            material.SetVector("_Window",new Vector4((float)((focused?run.MomentStart:run.RangeStart)/run.Duration),
                (float)((focused?run.MomentEnd:run.RangeEnd)/run.Duration),focused||run.HasRange?1:0,0));
        }
        public void Dispose()
        {
            if(shape){shape.SetActive(false);UnityEngine.Object.Destroy(shape);}
            if(mesh) UnityEngine.Object.Destroy(mesh);
        }
    }
}
