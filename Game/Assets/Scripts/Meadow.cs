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
        readonly List<int> falling=new List<int>(128);
        const int Span=16, Variants=4;
        static readonly Mesh[,] tiles=new Mesh[2,Variants];
        struct Patch { public MeshFilter Filter; public Vector3 Center; public int Variant; public bool Close; }
        readonly List<Patch> patches=new List<Patch>();
        readonly bool eco;
        Vector3 lastEye=new Vector3(0,999,0);
        public static int SharedVertices {
            get {
                int n=0;
                foreach(var m in tiles) if(m) n+=m.vertexCount;
                return n;
            }
        }
        static readonly int[] tops={Shader.PropertyToID("_Tip0"),Shader.PropertyToID("_Tip1"),Shader.PropertyToID("_Tip2")};
        static readonly int[] roots={Shader.PropertyToID("_Root0"),Shader.PropertyToID("_Root1"),Shader.PropertyToID("_Root2")};
        readonly Voyage g;
        readonly Transform root;
        bool dirty;
        static readonly Color[,] Tops={
            {RGB("bfdb67"), RGB("67dfb7"), RGB("f6c455")},
            {RGB("93daa4"), RGB("ce95f5"), RGB("ffae65")},
            {RGB("bbe075"),RGB("ffa3c8"),RGB("ffcc46")},
            {RGB("7bc9d3"),RGB("c592ee"),RGB("ffc051")},
            {RGB("9fd760"),RGB("66ded3"),RGB("ffb356")},
            {RGB("bfeeed"),RGB("899bfe"),RGB("ffca47")},
            {RGB("d6d866"),RGB("56c79d"),RGB("ff9536")},
            {RGB("92b66c"),RGB("f56e65"),RGB("ffcf3d")},
            {RGB("ece36c"),RGB("ea9dde"),RGB("ffa034")}};
        static readonly Color[,] Roots={
            {RGB("185936"), RGB("11544f"), RGB("89561a")},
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
                {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            status=new Color32[g.Cells];
            for(int i=0;i<g.Cells;i++) Mark(i,g.State(i),false);
            Flush();
            surface.SetTexture("_Beds",mask);
            Shader.SetGlobalTexture("_Harvest",mask);
            Shader.SetGlobalVector("_MeadowSize",new Vector4(g.Half*2,g.Length,0,0));
            eco=light;
            for(int n=0;n<3;n++)
            {
                surface.SetColor(tops[n],Tops[g.Region,n]);
                surface.SetColor(roots[n],Roots[g.Region,n]);
            }
            surface.enableInstancing=SystemInfo.supportsInstancing;
            // Each island reuses the same eight meshes. The per-island texture
            // supplies the crop, height variation and cutting state for each bed.
            for(int z=0;z<g.Depth;z+=Span)
            for(int x=0;x<g.Width;x+=Span)
            {
                bool occupied=false;
                for(int r=z;r<Mathf.Min(z+Span,g.Depth) && !occupied;r++)
                    for(int c=x;c<Mathf.Min(x+Span,g.Width);c++)
                        if(g.Planted(r*g.Width+c)) { occupied=true; break; }
                if(!occupied) continue;
                int variety=(x/Span+3*z/Span+g.Port+g.Season+x*z/(Span*Span)*2)%Variants;
                Vector3 at=new Vector3(x*Voyage.Pitch-g.Half,0,z*Voyage.Pitch);
                var tr=Place(root,"Seedbed",at,1,0,surface,false,Tile(0,variety));
                patches.Add(new Patch { Filter=tr.GetComponent<MeshFilter>(), Variant=variety,
                    Center=at+new Vector3(1,0,1)*(Span*Voyage.Pitch*.5f) });
            }
            Detail(new Vector3(g.X,0,g.Z));
        }
        public void Detail(Vector3 eye)
        {
            if(eco || (eye-lastEye).sqrMagnitude<1) return;
            lastEye=eye;
            for(int i=0;i<patches.Count;i++)
            {
                var patch=patches[i];
                bool close=(eye-patch.Center).sqrMagnitude<(patch.Close ? 30*30 : 27*27);
                if(close==patch.Close) continue;
                patch.Close=close;
                patch.Filter.sharedMesh=Tile(close ? 1:0,patch.Variant);
                patches[i]=patch;
            }
        }
        static Mesh Tile(int detail,int variant)
        {
            if(tiles[detail,variant]) return tiles[detail,variant];
            bool light=detail==0;
            var grass=new[] {new Template("grass0"),new Template("grass1"),new Template("grass2"),new Template("grass3")};
            var piles=new Template("piles"); var flowers=new Template("sprig");
            var rng=new System.Random(182+variant*57);
            var verts=new List<Vector3>(51000); var uvs=new List<Vector2>(51000);
            var colors=new List<Color32>(51000); var indices=new List<int>(110000);
            for(int z=0;z<Span;z++)
            for(int x=0;x<Span;x++)
            {
                var uv=new Vector2((x+.5f)*Voyage.Pitch,(z+.5f)*Voyage.Pitch);
                Vector3 center=new Vector3(uv.x,0,uv.y);
                float h=.87f+.30f*(float)rng.NextDouble();
                var rot=Quaternion.Euler(0,90*rng.Next(4),0);
                float sat=.86f+.14f*(float)rng.NextDouble();
                int kind=rng.Next(3);
                for(int part=0;part<3;part++)
                {
                    if(part==2 && rng.Next(13)!=0) continue;
                    Template t=part==0 ? grass[light ? 3 : kind] : part==1 ? piles : flowers;
                    int offset=verts.Count;
                    Quaternion turn=part==1 ? Quaternion.Euler(0,(float)rng.NextDouble()*360,0) : rot;
                    float size=part==1 ? .88f+.3f*(float)rng.NextDouble() : 1;
                    Vector3 scatter=part==1 ? new Vector3(.18f*((float)rng.NextDouble()-.5f),0,.18f*((float)rng.NextDouble()-.5f)) : Vector3.zero;
                    // Piles contain nine strips of seven vertices, in face order.
                    int vCount=part==1 && light ? 28 : t.V.Length;
                    for(int k=0;k<vCount;k++)
                    {
                        Vector3 v=turn*t.V[k];
                        Color32 color=t.C[k];
                        if(part==0) { v.y*=h; color.r=(byte)(color.r*sat); }
                        else if(part==2) { v*=.97f; v.y*=h; }
                        else v=v*size+scatter;
                        color.a=(byte)(part==1 ? 0 : part==2 ? 128 : 255);
                        verts.Add(center+v); uvs.Add(uv); colors.Add(color);
                    }
                    foreach(int k in t.T) if(k<vCount) indices.Add(k+offset);
                }
            }
            var mesh=new Mesh{name=light ? "Field / distant" : "Field / near"};
            mesh.SetVertices(verts); mesh.SetUVs(0,uvs); mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            var bounds=mesh.bounds; bounds.Expand(1.5f); mesh.bounds=bounds;
            mesh.UploadMeshData(true);
            return tiles[detail,variant]=mesh;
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
        public void Mark(int i,Bed bed,bool animate=true)
        {
            byte progress=status[i].g;
            if(animate && bed==Bed.Loose) { progress=254; falling.Add(i); }
            byte lay=animate ? status[i].a : (byte)128;
            if(animate && bed==Bed.Loose) lay=(byte)(128+120*Mathf.Cos((g.Heading+36)*Mathf.Deg2Rad));
            status[i]=new Color32((byte)(bed==Bed.Growing ? g.Split(i) ? 38 : 0 : bed==Bed.Loose ? 128 : 255),
                progress,(byte)(g.Planted(i) ? 129+63*g.Breed(i)-(g.Coast.Plot[i] ? 18 : 0) : 0),lay);
            dirty=true;
        }
        public void Flush()
        {
            int decay=Mathf.Max(1,Mathf.CeilToInt(785*Time.unscaledDeltaTime));
            for(int k=falling.Count-1;k>=0;k--)
            {
                int i=falling[k];
                status[i].g=(byte)Mathf.Max(0,status[i].g-decay);
                if(status[i].g==0) falling.RemoveAt(k);
                dirty=true;
            }
            if(!dirty) return;
            mask.SetPixels32(status); mask.Apply(false,false); dirty=false;
        }
        public void Release()
        {
            Object.Destroy(surface); Object.Destroy(mask);
        }
    }
}
