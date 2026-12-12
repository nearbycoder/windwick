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
        static class Templates
        {
            public static readonly Template[] Grass={new Template("grass0"),new Template("grass1"),new Template("grass2"),new Template("grass3")};
            public static readonly Template Piles=new Template("piles"), Flowers=new Template("sprig");
        }
        readonly Texture2D mask;
        readonly Material surface;
        readonly Color32[] status;
        readonly List<int> falling=new List<int>(128);
        const int Span=16, Variants=4;
        static readonly Mesh[,] tiles=new Mesh[3,Variants];
        struct Patch { public MeshFilter Filter; public Vector3 Center; public int Variant, Level; }
        readonly List<Patch> patches=new List<Patch>();
        readonly bool eco;
        bool overview;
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
            // Each island reuses the same set of meshes. The per-island texture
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
        public void Detail(Vector3 eye,bool wide=false)
        {
            if(overview==wide && (eco || wide || (eye-lastEye).sqrMagnitude<1)) return;
            overview=wide;
            lastEye=eye;
            for(int i=0;i<patches.Count;i++)
            {
                var patch=patches[i];
                bool close=!eco && (eye-patch.Center).sqrMagnitude<(patch.Level==1 ? 30*30 : 27*27);
                int level=wide ? 2 : close ? 1 : 0;
                if(level==patch.Level) continue;
                patch.Level=level;
                patch.Filter.sharedMesh=Tile(level,patch.Variant);
                patches[i]=patch;
            }
        }
        static Mesh Tile(int detail,int variant)
        {
            if(tiles[detail,variant]) return tiles[detail,variant];
            bool light=detail!=1,chart=detail==2;
            var grass=Templates.Grass;
            var piles=Templates.Piles; var flowers=Templates.Flowers;
            var rng=new System.Random(182+variant*57);
            int capacity=chart ? 9100 : light ? 24400 : 51000;
            var verts=new List<Vector3>(capacity); var uvs=new List<Vector2>(capacity);
            var colors=new List<Color32>(capacity); var indices=new List<int>(capacity*3);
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
                    if(part==2 && (rng.Next(13)!=0 || chart)) continue;
                    Template t=part==0 ? grass[light ? 3 : kind] : part==1 ? piles : flowers;
                    int offset=verts.Count;
                    Quaternion turn=part==1 ? Quaternion.Euler(0,(float)rng.NextDouble()*360,0) : rot;
                    float size=part==1 ? .88f+.3f*(float)rng.NextDouble() : 1;
                    Vector3 scatter=part==1 ? new Vector3(.18f*((float)rng.NextDouble()-.5f),0,.18f*((float)rng.NextDouble()-.5f)) : Vector3.zero;
                    // Piles contain nine strips of seven vertices, in face order.
                    // The overhead view only needs one three-blade tuft
                    // and two clipping strips per cell. Retain every cell.
                    int vCount=chart ? (part==0 ? 21 : 14) : part==1 && light ? 28 : t.V.Length;
                    for(int k=0;k<vCount;k++)
                    {
                        Vector3 v=turn*t.V[k];
                        Color32 color=t.C[k];
                        if(part==0) { v.y*=h; color.r=(byte)(color.r*sat); }
                        else if(part==2) { v*=.97f; v.y*=h; }
                        else v=v*size+scatter;
                        if(chart) { v.x*=1.22f; v.z*=1.22f; }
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
        // One shared chunk with a half-resolution mask for the coast in
        // front of the boat. The mask follows saved cuttings on each visit.
        public sealed class Approach
        {
            const int Side=128, Block=32;
            readonly Transform root;
            readonly Texture2D beds;
            readonly Color32[] crop=new Color32[Side*Side];
            readonly Material surface;
            readonly Transform[] blocks=new Transform[(Side/Block)*(Side/Block)];
            public Approach()
            {
                surface=Surface("Grass");
                surface.enableInstancing=SystemInfo.supportsInstancing;
                beds=new Texture2D(Side,Side,TextureFormat.RGBA32,false,true) {
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                surface.SetTexture("_Beds",beds);
                root=new GameObject("Outer meadow").transform;
                var mesh=OuterTile();
                for(int j=0;j<blocks.Length;j++)
                    blocks[j]=Place(root,"Distant crop",Vector3.zero,1,0,surface,false,mesh);
                Hide();
            }
            public void Hide() => root.gameObject.SetActive(false);
            public void Show(Voyage g,int p,Transform parent)
            {
                root.SetParent(parent,false);
                var coast=Coastline.At(p);
                int w=Route.Width(p),d=Route.Depth(p);
                System.Array.Clear(crop,0,crop.Length);
                int active=0;
                for(int y=0;y<d;y+=2)
                for(int x=0;x<w;x+=2) {
                    int id=y*w+x;
                    if(!coast.Soil[id] || !g.Standing(p,id)) continue;
                    int type=Voyage.Crop(p,g.Season,(x+.5f)*Voyage.Pitch-coast.Half,(y+.5f)*Voyage.Pitch);
                    crop[(y/2)*Side+x/2]=new Color32(0,0,(byte)(129+63*type),128);
                    active|=1<<((y/2/Block)*(Side/Block)+x/2/Block);
                }
                for(int j=0;j<3;j++) {
                    surface.SetColor(tops[j],Tops[p/6,j]);
                    surface.SetColor(roots[j],Roots[p/6,j]);
                }
                beds.SetPixelData(crop,0); beds.Apply(false,false);
                root.localPosition=new Vector3(-coast.Half-.5f*Voyage.Pitch,0,-coast.Mid-.5f*Voyage.Pitch);
                var start=root.position;
                surface.SetVector("_Offshore",new Vector4(start.x,start.z,1/(Side*Voyage.Pitch*2),0));
                for(int j=0;j<blocks.Length;j++) {
                    blocks[j].localPosition=new Vector3(j%(Side/Block),0,j/(Side/Block))*(Block*Voyage.Pitch*2);
                    blocks[j].gameObject.SetActive((active&(1<<j))!=0);
                }
                root.gameObject.SetActive(true);
            }
            static Mesh OuterTile()
            {
                var t=Templates.Grass[3];
                int cells=Block*Block;
                var v=new Vector3[cells*t.V.Length];
                var uv=new Vector2[v.Length];
                var rgb=new Color32[v.Length];
                var tr=new int[cells*t.T.Length];
                for(int i=0;i<cells;i++) {
                    float x=(2*(i%Block)+1)*Voyage.Pitch,z=(2*(i/Block)+1)*Voyage.Pitch;
                    float h=1+.21f*Mathf.Sin(i*.812f);
                    int start=i*t.V.Length;
                    for(int n=0;n<t.V.Length;n++) {
                        var point=t.V[n];
                        v[start+n]=new Vector3(x+2*point.x,h*point.y,z+2*point.z);
                        uv[start+n]=new Vector2(x,z); rgb[start+n]=t.C[n];
                    }
                    for(int n=0;n<t.T.Length;n++) tr[i*t.T.Length+n]=start+t.T[n];
                }
                var mesh=new Mesh{name="Approach crop"};
                if(v.Length>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices=v; mesh.colors32=rgb; mesh.uv=uv; mesh.triangles=tr;
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
        public void Mark(int i,Bed bed,bool animate=true)
        {
            byte progress=status[i].g;
            if(animate && bed==Bed.Loose) { progress=254; falling.Add(i); }
            byte lay=(byte)(bed==Bed.Growing ? 128 : g.AgainstGrain(i) ? 23 : 233);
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
            mask.SetPixelData(status,0); mask.Apply(false,false); dirty=false;
        }
        public void Release()
        {
            Object.Destroy(surface); Object.Destroy(mask);
        }
    }
}
