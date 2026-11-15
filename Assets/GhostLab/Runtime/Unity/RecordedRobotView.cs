using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace GhostLab
{
    // Source URDF geometry only. Nominal LeRobot joint mapping is explicitly unverified.
    public sealed class RecordedRobotView : IDisposable
    {
        [Serializable] public sealed class Visual { public string meshResource; public double[] xyz, rpy, scale, color; }
        [Serializable] public sealed class Link { public string name; public Visual[] visuals; }
        [Serializable] public sealed class Joint
        { public string name, type, parent, child; public double[] originXyz, originRpy, axis; public double limitLower, limitUpper; }
        [Serializable] public sealed class Profile
        { public int schemaVersion; public string profileId, rootLink, mappingId, sourceUrdfSha256; public bool mappingVerified;
          public Link[] links; public Joint[] joints; public double[] displayJointOffsetsDegrees; }
        public Transform Root { get; }
        public int TriangleCount { get; private set; }
        readonly Profile profile;
        readonly Dictionary<string, Transform> links = new Dictionary<string, Transform>();
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly List<Transform> bones = new List<Transform>();
        readonly bool skeleton;
        readonly List<TipStep> tipChain = new List<TipStep>();
        readonly List<Renderer> emphasized=new List<Renderer>();
        readonly MaterialPropertyBlock emphasis=new MaterialPropertyBlock();
        bool strongEmphasis;
        struct TipStep { public Vector3 offset, axis; public Quaternion origin; public int angle; }
        static readonly string[] ArmNames = { "shoulder_pan", "shoulder_lift", "elbow_flex", "wrist_flex", "wrist_roll" };
        static readonly string[] NoteJoints={"base","shoulder","elbow","wrist","roll","gripper"};
        public void Emphasize(string joint)
        {
            ClearEmphasis();
            int index=Array.IndexOf(NoteJoints,joint);
            if(index<0)return;
            var axis=Array.Find(profile.joints,j=>j.name==(index==5?"gripper":ArmNames[index]));
            if(axis==null)return;
            var pivot=links[axis.child];
            foreach(Transform part in pivot)
            {
                if(part.name!="Source visual" || !part.TryGetComponent<Renderer>(out var renderer))continue;
                emphasized.Add(renderer);
            }
            strongEmphasis=true;SetEmphasisStrength(false);
        }
        public void SetEmphasisStrength(bool strong)
        {
            if(strongEmphasis==strong)return;
            strongEmphasis=strong;
            emphasis.SetColor("_BaseColor",strong?new Color(1,.85f,.25f):new Color(.90f,.64f,.31f));
            foreach(var renderer in emphasized)renderer.SetPropertyBlock(emphasis);
        }
        public void ClearEmphasis()
        {foreach(var r in emphasized)if(r)r.SetPropertyBlock(null);emphasized.Clear();}

        public RecordedRobotView(WorkbenchView view, Profile definition, Material material, bool skeleton)
        {
            profile = definition; this.skeleton = skeleton;
            if (profile.schemaVersion != 1 || profile.links == null || profile.joints == null)
                throw new InvalidDataException("Unsupported SO-101 model profile");
            if (profile.displayJointOffsetsDegrees!=null && (profile.displayJointOffsetsDegrees.Length!=5 ||
                Array.Exists(profile.displayJointOffsetsDegrees,v=>!Point.Finite(v))))
                throw new InvalidDataException("Invalid display joint offsets");
            string tip="gripper_frame_link";
            while (tip!=profile.rootLink)
            {
                var joint=Array.Find(profile.joints,j=>j.child==tip);
                if (joint==null || tipChain.Count>=profile.joints.Length) throw new InvalidDataException("Invalid SO-101 TCP chain");
                tipChain.Add(new TipStep { offset=RosVector(joint.originXyz), origin=RosRotation(joint.originRpy),
                    axis=RosVector(joint.axis), angle=Array.IndexOf(ArmNames,joint.name) });
                tip=joint.parent;
            }
            tipChain.Reverse();
            Root = new GameObject(skeleton ? "Recorded target skeleton" : "Recorded measured SO-101").transform;
            Root.SetParent(view.Table, false);
            PlaceForReview(false,false);
            Material servoMaterial = skeleton ? material : view.PartMaterial(new Color(.23f,.26f,.27f),.27f);
            if (!skeleton) servoMaterial.SetFloat("_HardwareMask",1);
            Material jawMaterial = skeleton ? material : view.PartMaterial(new Color(.30f,.62f,.54f),.42f);
            // Both stands share a quiet navy so the arms, not the plinths, carry the colour.
            var stand=view.PartMaterial(skeleton?new Color(.18f,.22f,.28f):new Color(.20f,.25f,.31f),.30f);
            if (!skeleton) stand.SetFloat("_StandContact",1);
            view.Solid("Review stand",PrimitiveType.Cube,Root,new Vector3(0,-.04445f,0),new Vector3(.14f,.0841f,.14f),stand);
            foreach (Link link in profile.links)
            {
                var node = new GameObject(link.name).transform; node.SetParent(Root, false); links.Add(link.name, node);
                if (skeleton || link.visuals == null) continue;
                foreach (Visual visual in link.visuals)
                {
                    bool servo=visual.meshResource.IndexOf("sts3215",StringComparison.OrdinalIgnoreCase)>=0;
                    if (!meshes.TryGetValue(visual.meshResource, out Mesh mesh))
                    {
                        var asset = Resources.Load<TextAsset>(visual.meshResource);
                        if (!asset) throw new InvalidDataException("Missing SO-101 mesh: " + visual.meshResource);
                        mesh = ReadStl(asset.bytes,servo); meshes.Add(visual.meshResource, mesh);
                        TriangleCount += mesh.triangles.Length / 3;
                        mesh.UploadMeshData(true);
                    }
                    var shape = new GameObject("Source visual"); shape.transform.SetParent(node, false);
                    shape.transform.localPosition = RosVector(visual.xyz);
                    shape.transform.localRotation = RosRotation(visual.rpy);
                    if (visual.scale != null && visual.scale.Length == 3)
                        shape.transform.localScale = new Vector3((float)visual.scale[1], (float)visual.scale[2], (float)visual.scale[0]);
                    shape.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = shape.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = servo ? servoMaterial :
                        (link.name=="gripper_link" || link.name=="moving_jaw_so101_v1_link") ? jawMaterial : material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                }
            }
            foreach (Joint joint in profile.joints)
            {
                Transform child = links[joint.child]; child.SetParent(links[joint.parent], false);
                child.localPosition = RosVector(joint.originXyz); child.localRotation = RosRotation(joint.originRpy);
                if (skeleton)
                    bones.Add(view.Solid("Target link " + joint.name, PrimitiveType.Cylinder, Root, default, Vector3.one, material));
            }
            Root.gameObject.SetActive(false);
        }
        public void PlaceForReview(bool live, bool right)
        {
            Root.localPosition = live
                ? new Vector3(right ? .27f : -.27f, .082f, .06f)
                : new Vector3(skeleton ? .07f : -.22f, .082f, .12f);
            Root.localRotation = live ? Quaternion.identity : Quaternion.Euler(0,90,0);
        }
        internal static readonly Vector3 DemoBase=new Vector3(-.244f,.082f,.075f);
        public void PlaceRecording(bool paired,bool demo=false)
        {
            PlaceForReview(false,false);
            if (demo) Root.localPosition=DemoBase;
            else if (!paired) Root.localPosition=new Vector3(-.08f,.082f,.09f);
        }
        public Vector3 TipFromJoints(double[] radians) => ForwardChain(radians,null);
        internal Vector3[] PoseOutline(double[] radians)
        {
            var points=new Vector3[tipChain.Count+1];
            ForwardChain(radians,points);
            return points;
        }
        Vector3 ForwardChain(double[] radians,Vector3[] points)
        {
            Vector3 point=Vector3.zero; Quaternion rotation=Quaternion.identity;
            int index=1;
            foreach (var step in tipChain)
            {
                point+=rotation*step.offset;
                if (points!=null) points[index++]=point;
                rotation*=step.origin;
                if (step.angle>=0) rotation*=Quaternion.AngleAxis(-(float)(DisplayAngle(radians,step.angle)*Mathf.Rad2Deg),step.axis);
            }
            return point;
        }
        // The 1.09% closed reading and 31.93% reading on a 66 mm cylinder were
        // measured on the Neubius arm. The upper endpoint is the URDF travel limit.
        public static double JawRadians(double? percent,int? ticks,double lower,double upper)
        {
            if (ticks.HasValue)
            {
                if (ticks.Value<=2030) return lower;
                if (ticks.Value>=3311) return upper;
                percent=(ticks.Value-2030)*100.0/(3311-2030);
            }
            if (!percent.HasValue || !Point.Finite(percent.Value)) return 0;
            double value=Math.Max(1.09,Math.Min(100,percent.Value));
            const double aroundCylinder=.778;
            if (value<=31.93) return lower+(aroundCylinder-lower)*(value-1.09)/(31.93-1.09);
            return aroundCylinder+(upper-aroundCylinder)*(value-31.93)/(100-31.93);
        }
        double DisplayAngle(double[] radians,int joint) =>
            radians[joint]+(profile.displayJointOffsetsDegrees?[joint]??0)*Math.PI/180;
        public void Show(double[] radians, bool valid,double? grip=null,int? ticks=null)
        {
            Root.gameObject.SetActive(valid && radians != null && radians.Length == 5);
            if (!Root.gameObject.activeSelf) return;
            foreach (Joint joint in profile.joints)
            {
                int index = Array.IndexOf(ArmNames, joint.name);
                double value = index >= 0 ? DisplayAngle(radians,index) : joint.name=="gripper"
                    ? JawRadians(grip,ticks,joint.limitLower,joint.limitUpper) : 0;
                links[joint.child].localRotation = RosJointRotation(joint.originRpy,joint.axis,value);
            }
            if (!skeleton) return;
            for (int i = 0; i < profile.joints.Length; i++)
            {
                Joint joint = profile.joints[i]; Transform bone = bones[i];
                Vector3 a = Root.InverseTransformPoint(links[joint.parent].position), b = Root.InverseTransformPoint(links[joint.child].position);
                bone.localPosition = (a + b) / 2;
                bone.localRotation = (b - a).sqrMagnitude > 1e-10f ? Quaternion.FromToRotation(Vector3.up, b - a) : Quaternion.identity;
                bone.localScale = new Vector3(.0042f, (b - a).magnitude / 2, .0042f);
            }
        }
        public static Vector3 RosVector(double[] a) => a == null ? Vector3.zero : new Vector3(-(float)a[1], (float)a[2], (float)a[0]);
        static Vector3 RosVector(Vector3 a) => new Vector3(-a.y, a.z, a.x);
        public static Quaternion RosRotation(double[] rpy)
        {
            if (rpy == null) return Quaternion.identity;
            Quaternion r = Quaternion.AngleAxis((float)rpy[2] * Mathf.Rad2Deg, Vector3.forward) *
                Quaternion.AngleAxis((float)rpy[1] * Mathf.Rad2Deg, Vector3.up) *
                Quaternion.AngleAxis((float)rpy[0] * Mathf.Rad2Deg, Vector3.right);
            return Quaternion.LookRotation(RosVector(r * Vector3.right), RosVector(r * Vector3.forward));
        }
        public static Quaternion RosJointRotation(double[] originRpy,double[] axis,double radians) =>
            RosRotation(originRpy) * Quaternion.AngleAxis(-(float)(radians*Mathf.Rad2Deg),RosVector(axis));
        static bool ServoScrew(Vector3 center)
        {
            // Existing STS3215 screw faces in the source STL (Unity y is source z).
            var cap=new Vector2(center.z+.02075f,Mathf.Abs(center.x)-.01025f);
            var shaft=new Vector2(center.z-.0125f,center.x);
            return (center.y>.0145f && center.y<.0159f && cap.sqrMagnitude<.0018f*.0018f) ||
                (center.y>.0186f && shaft.sqrMagnitude<.00265f*.00265f);
        }
        static Mesh ReadStl(byte[] data,bool servo)
        {
            if (data.Length < 84) throw new InvalidDataException("Truncated STL");
            int count = checked((int)BitConverter.ToUInt32(data, 80));
            if (count < 1 || count > 1000000 || 84L + count * 50L != data.Length) throw new InvalidDataException("Invalid binary STL");
            var vertices = new Vector3[count * 3]; var normals = new Vector3[count * 3]; var triangles = new int[count * 3];
            var finish=servo?new Color32[vertices.Length]:null;
            for (int i = 0; i < count; i++)
            {
                int offset = 84 + i * 50;
                Vector3 normal = RosVector(new Vector3(BitConverter.ToSingle(data, offset), BitConverter.ToSingle(data, offset + 4), BitConverter.ToSingle(data, offset + 8)));
                for (int j = 0; j < 3; j++)
                {
                    int p = offset + 12 + j * 12;
                    vertices[i * 3 + j] = RosVector(new Vector3(BitConverter.ToSingle(data, p), BitConverter.ToSingle(data, p + 4), BitConverter.ToSingle(data, p + 8)));
                    normals[i * 3 + j] = normal;
                }
                triangles[i * 3] = i * 3; triangles[i * 3 + 1] = i * 3 + 2; triangles[i * 3 + 2] = i * 3 + 1;
                if (servo)
                {
                    int p=i*3;
                    byte mask=ServoScrew((vertices[p]+vertices[p+1]+vertices[p+2])/3)?(byte)255:(byte)0;
                    finish[p]=finish[p+1]=finish[p+2]=new Color32(255,255,255,mask);
                }
            }
            var mesh = new Mesh { name = "Source SO-101 STL", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices; mesh.normals = normals; mesh.triangles = triangles; mesh.RecalculateBounds();
            if (finish!=null) mesh.colors32=finish;
            return mesh;
        }
        public void Dispose()
        {
            foreach (Mesh mesh in meshes.Values) UnityEngine.Object.Destroy(mesh);
            if (Root) UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
