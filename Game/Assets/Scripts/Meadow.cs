using System.Collections.Generic;
using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    // One texture lookup per vertex, one texel per bed. A swing changes the
    // state of many blades without rebuilding meshes or spawning objects.
    public sealed class Meadow
    {
        sealed class Template
        {
            public Vector3[] V;
            public Color32[] C;
            public int[] T;
            public Template(string id) { Mesh m=Get(id); var v=m.vertices; var c=m.colors32; T=m.triangles;
                var ids=new Dictionary<Vector3,int>();
                var pts=new List<Vector3>(); var colors=new List<Color32>();
                for(int i=0;i<T.Length;i++) {
                    int k=T[i];
                    if(!ids.TryGetValue(v[k],out int index)) {
                        index=pts.Count; ids.Add(v[k],index);
                        pts.Add(v[k]); colors.Add(c[k]);
                    }
                    T[i]=index;
                }
                V=pts.ToArray(); C=colors.ToArray(); }
        }
        readonly Texture2D mask;
        readonly Material surface;
        readonly Color32[] status;
        readonly List<Mesh> batches=new List<Mesh>();
        readonly Voyage g;
        readonly Transform root;
        bool dirty;
        static readonly Color[,] Tops={
            {RGB("bce852"), RGB("57e5c5"), RGB("ffcd49")},
            {RGB("93daa4"), RGB("ce95f5"), RGB("ffae65")},
            {RGB("bbe075"),RGB("ffa3c8"),RGB("ffcc46")},
            {RGB("7bc9d3"),RGB("c592ee"),RGB("ffc051")},
            {RGB("9fd760"),RGB("66ded3"),RGB("ffb356")},
            {RGB("bfeeed"),RGB("899bfe"),RGB("ffca47")},
            {RGB("d6d866"),RGB("56c79d"),RGB("ff9536")},
            {RGB("92b66c"),RGB("f56e65"),RGB("ffcf3d")},
            {RGB("ece36c"),RGB("ea9dde"),RGB("ffa034")}};
        static readonly Color[,] Roots={
            {RGB("277328"), RGB("126a54"), RGB("b26716")},
            {RGB("23594f"), RGB("573692"), RGB("a75944")},
            {RGB("4b8030"),RGB("893c69"),RGB("956520")},
            {RGB("214064"),RGB("563299"),RGB("82442a")},
            {RGB("3e6e30"),RGB("155673"),RGB("8e4926")},
            {RGB("367483"),RGB("2b3f89"),RGB("bd571e")},
            {RGB("8c7928"),RGB("11684d"),RGB("ad4010")},
            {RGB("373c45"),RGB("932e39"),RGB("ce5c24")},
            {RGB("567134"),RGB("9f4572"),RGB("c04e1c")}};
        public Meadow(Transform parent,Voyage voyage,bool light)
        {
            g=voyage; root=parent;
            surface=Surface("Grass");
            mask=new Texture2D(g.Width,g.Depth,TextureFormat.RGBA32,false,true)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            status=new Color32[g.Cells];
            for(int i=0;i<g.Cells;i++) Mark(i,g.State(i));
            Flush();
            surface.SetTexture("_Beds",mask);
            Shader.SetGlobalTexture("_Harvest",mask);
            Shader.SetGlobalVector("_MeadowSize",new Vector4(g.Half*2,g.Length,0,0));
            var grass=new[] {new Template("grass0"),new Template("grass1"),new Template("grass2"),new Template("grass3")};
            var piles=new Template("piles"); var flowers=new Template("sprig");
            var rng=new System.Random(182+g.Season*37+g.Port*57);
            var verts=new List<Vector3>(55000); var uvs=new List<Vector2>(55000);
            var colors=new List<Color32>(55000); var indices=new List<int>(85000);
            const int span=18;
            for(int start=0;start<g.Depth;start+=span)
            for(int left=0;left<g.Width;left+=span)
            {
                verts.Clear(); uvs.Clear(); colors.Clear(); indices.Clear();
                for(int z=start;z<Mathf.Min(g.Depth,start+span);z++)
                for(int x=left;x<Mathf.Min(g.Width,left+span);x++)
                {
                    int i=z*g.Width+x;
                    if(!g.Planted(i)) continue;
                    int type=g.Breed(i);
                    var uv=new Vector2((x+.5f)/g.Width,(z+.5f)/g.Depth);
                    Vector3 center=new Vector3(g.BedX(i),0,g.BedZ(i));
                    float h=.93f+(float)rng.NextDouble()*.37f+.18f*Mathf.Sin(.46f*x+.38f*z)+(type==2 ? .2f : 0);
                    var rot=Quaternion.Euler(0,90*rng.Next(4),0);
                    float sat=.86f+.18f*(float)rng.NextDouble();
                    for(int part=0;part<3;part++)
                    {
                        if(part==2 && rng.Next(light ? 23 : 13)!=0) continue;
                        Template t=part==0 ? grass[light ? 3 : rng.Next(3)] : part==1 ? piles : flowers;
                        int offset=verts.Count;
                        int vCount=part==1 ? 16 : t.V.Length;
                        for(int k=0;k<vCount;k++)
                        {
                            Vector3 v=rot*t.V[k];
                            Color32 color=t.C[k];
                            if(part==0)
                            {
                                v.y*=h;
                                Color c=Color.Lerp(Roots[g.Region,type],Tops[g.Region,type],v.y*.92f+.075f);
                                c*=sat*(color.r/255f);
                                color=c;
                            }
                            else if(part==2) v*=1.45f;
                            color.a=(byte)(part==1 ? 0 : 255);
                            verts.Add(center+v); uvs.Add(uv); colors.Add(color);
                        }
                        foreach(int k in t.T) if(k<vCount) indices.Add(k+offset);
                    }
                }
                if(verts.Count==0) continue;
                var mesh=new Mesh{name="Meadow"};
                mesh.SetVertices(verts); mesh.SetUVs(0,uvs); mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                var bounds=mesh.bounds; bounds.Expand(1); mesh.bounds=bounds;
                mesh.UploadMeshData(true);
                batches.Add(mesh);
                Place(root,"Seedbed",Vector3.zero,1,0,surface,false,mesh);
            }
        }
        // A single lightweight batch for the nearest approaching harbor.
        // Look up the archived cuts without bringing another island online.
        public static Mesh Offshore(Voyage game,int port)
        {
            var c=Coastline.At(port);
            int w=Route.Width(port);
            var t=new Template("grass3");
            var v=new List<Vector3>();
            var rgb=new List<Color32>();
            var tr=new List<int>();
            for(int i=0;i<c.Soil.Length;i++)
            {
                if(i%w%2!=0 || i/w%2!=0 || !c.Soil[i] || !game.Standing(port,i)) continue;
                float x=(i%w+.5f)*Voyage.Pitch-c.Half,z=(i/w+.5f)*Voyage.Pitch;
                int type=Voyage.Crop(port,game.Season,x,z);
                int start=v.Count;
                float h=1+.21f*Mathf.Sin(i*.812f);
                foreach(var p in t.V)
                {
                    v.Add(new Vector3(x+2*p.x,h*p.y,z+2*p.z-c.Mid));
                    rgb.Add(Color.Lerp(Roots[port/6,type],Tops[port/6,type],p.y+.25f));
                }
                foreach(int j in t.T) tr.Add(start+j);
            }
            var mesh=new Mesh { name="Distant grass",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetColors(rgb); mesh.SetTriangles(tr,0);
            mesh.RecalculateNormals(); mesh.UploadMeshData(true); return mesh;
        }
        public void Mark(int i,Bed bed)
        {
            status[i]=new Color32((byte)(bed==Bed.Growing ? g.Split(i) ? 38 : 0 : bed==Bed.Loose ? 128 : 255),0,0,255);
            dirty=true;
        }
        public void Flush()
        {
            if(!dirty) return;
            mask.SetPixels32(status); mask.Apply(false,false); dirty=false;
        }
        public void Release()
        {
            foreach(var mesh in batches) Object.Destroy(mesh);
            Object.Destroy(surface); Object.Destroy(mask);
        }
    }
}
