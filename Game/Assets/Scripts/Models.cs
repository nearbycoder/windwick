using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Windwick
{
    public static class Models
    {
        static readonly Dictionary<string,Mesh> meshes = new Dictionary<string,Mesh>();
        public static Material Coast, Enamel, Machine, Lawn, Sky, Sea, Glow, Beam;
        public static Material Surface(string name) => new Material(Resources.Load<Shader>("Light/"+name));
        public static Mesh Get(string id) => meshes[id];

        public static void Import()
        {
            if(Coast!=null) return;
            meshes.Clear();
            foreach(var file in Resources.LoadAll<TextAsset>("Models"))
            using(var r=new BinaryReader(new MemoryStream(file.bytes)))
            {
                if(r.ReadInt32()!=0x31444e57) throw new InvalidDataException(file.name);
                int models=r.ReadInt32();
                for(int m=0;m<models;m++)
                {
                    string id=r.ReadString();
                    int count=r.ReadInt32(), size=r.ReadInt32();
                    var points=new Vector3[count];
                    var normals=new Vector3[count];
                    var colors=new Color32[count];
                    var triangles=new int[size];
                    for(int i=0;i<count;i++)
                    {
                        points[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        normals[i]=new Vector3(r.ReadSByte(),r.ReadSByte(),r.ReadSByte())/127f;
                        colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                    }
                    for(int i=0;i<size;i++) triangles[i]=r.ReadInt32();
                    var mesh=new Mesh{name=id};
                    if(count>65535) mesh.indexFormat=IndexFormat.UInt32;
                    mesh.vertices=points; mesh.normals=normals; mesh.colors32=colors; mesh.triangles=triangles;
                    mesh.RecalculateBounds(); meshes.Add(id,mesh);
                }
            }
            var fields=new Texture2D(512,512,TextureFormat.RGBA32,true,true) {
                name="Wind and wear", filterMode=FilterMode.Trilinear, wrapMode=TextureWrapMode.Repeat
            };
            fields.SetPixelData(Resources.Load<TextAsset>("Light/SurfaceFields").bytes,0);
            fields.Apply(true,true);
            Shader.SetGlobalTexture("_Fields",fields);
            Coast=Surface("Coast");
            Coast.enableInstancing=SystemInfo.supportsInstancing;
            Lawn=Surface("Coast"); Lawn.SetFloat("_Lawn",1);
            Enamel=Surface("Coast"); Enamel.SetFloat("_Tool",1);
            Machine=new Material(Enamel);
            Sky=Surface("Sky"); Sea=Surface("Sea"); Glow=Surface("Glow"); Beam=Surface("Beam");
        }

        public static Transform Place(Transform parent,string name,Vector3 pos, float scale=1,
            float yaw=0,Material material=null,bool cast=true,Mesh mesh=null)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            var tr=go.transform; tr.SetParent(parent,false); tr.localPosition=pos;
            tr.localRotation=Quaternion.Euler(0,yaw,0); tr.localScale=Vector3.one*scale;
            go.GetComponent<MeshFilter>().sharedMesh=mesh ? mesh : Get(name);
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material ? material : Coast;
            if(!cast) renderer.shadowCastingMode=ShadowCastingMode.Off;
            return tr;
        }
        public static Color RGB(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }
    }
}
