using System.Collections.Generic;
using UnityEngine;

namespace GhostLab
{
    // A fixed axonometric projection of the saved sample, generated only on card changes.
    internal static class ReviewPoseIcon
    {
        public static Mesh Create(Vector3[] joints)
        {
            var projected=new Vector2[joints.Length];
            var min=new Vector2(float.MaxValue,float.MaxValue); var max=-min;
            for(int i=0;i<joints.Length;i++)
            {
                var p=joints[i];
                projected[i]=new Vector2(.82f*p.z+.57f*p.x,p.y+.23f*p.z-.33f*p.x);
                min=Vector2.Min(min,projected[i]); max=Vector2.Max(max,projected[i]);
            }
            float scale=Mathf.Min(.070f/Mathf.Max(.001f,max.x-min.x),.031f/Mathf.Max(.001f,max.y-min.y));
            var center=(min+max)*.5f;
            for(int i=0;i<projected.Length;i++) projected[i]=(projected[i]-center)*scale;
            var vertices=new List<Vector3>(); var colors=new List<Color32>(); var indices=new List<int>();
            void Vertex(Vector2 at,Color32 color){vertices.Add(at);colors.Add(color);}
            void Disc(Vector2 at,float radius,Color32 color)
            {
                int offset=vertices.Count; Vertex(at,color);
                for(int i=0;i<12;i++)
                {
                    float angle=i*Mathf.PI/6;
                    Vertex(at+radius*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)),color);
                    indices.AddRange(new[]{offset,offset+1+(i+1)%12,offset+1+i});
                }
            }
            Color32 ivory=new Color32(212,211,179,255),mint=new Color32(78,159,125,255);
            for(int i=1;i<projected.Length;i++)
            {
                Vector2 a=projected[i-1],b=projected[i],d=(b-a).normalized;
                Vector2 n=new Vector2(-d.y,d.x)*.00145f; int offset=vertices.Count;
                var color=i==projected.Length-1?mint:ivory;
                Vertex(a+n,color); Vertex(b+n,color); Vertex(b-n,color); Vertex(a-n,color);
                indices.AddRange(new[]{offset,offset+1,offset+2,offset,offset+2,offset+3});
            }
            for(int i=0;i<projected.Length-1;i++) Disc(projected[i],.0019f,ivory);
            Disc(projected[projected.Length-1],.0027f,new Color32(255,145,48,255));
            var mesh=new Mesh{name="Saved measured pose"};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
