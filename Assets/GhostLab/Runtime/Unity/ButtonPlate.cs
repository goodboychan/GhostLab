using System.Collections.Generic;
using UnityEngine;

namespace GhostLab
{
    internal static class ButtonPlate
    {
        // The visible mesh sits inside the original rectangular pinch target.
        internal static Mesh Create(float width)
        {
            const float height=.054f, radius=.005f;
            const int ringSize=16;
            var vertices=new List<Vector3>(); var colors=new List<Color32>(); var indices=new List<int>();
            void Ring(float inset,float depth,byte shade)
            {
                for(int corner=0;corner<4;corner++)
                {
                    var center=new Vector2((corner==0 || corner==3?1:-1)*(width*.5f-.002f-radius),
                        (corner<2?1:-1)*(height*.5f-.002f-radius));
                    for(int j=0;j<4;j++)
                    {
                        float angle=(corner*90+j*30)*Mathf.Deg2Rad;
                        Vector2 p=center+(radius-inset)*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                        vertices.Add(new Vector3(p.x/width,p.y/height,depth));
                        colors.Add(new Color32(shade,shade,shade,255));
                    }
                }
            }
            Ring(.0014f,-.5f,255); Ring(0,-.43f,222); Ring(0,-.12f,155);
            for(int i=1;i<ringSize-1;i++) indices.AddRange(new[]{0,i+1,i});
            for(int ring=0;ring<2;ring++)
                for(int i=0;i<ringSize;i++)
                {
                    int a=ring*ringSize+i,b=ring*ringSize+(i+1)%ringSize;
                    indices.AddRange(new[]{a,b,b+ringSize,a,b+ringSize,a+ringSize});
                }
            for(int i=1;i<ringSize-1;i++) indices.AddRange(new[]{2*ringSize,2*ringSize+i,2*ringSize+i+1});
            var mesh=new Mesh{name="Rounded button plate"};
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0); mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
