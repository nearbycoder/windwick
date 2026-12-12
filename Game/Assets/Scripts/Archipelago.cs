using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    // Metres in a shared ocean. Shift the whole sea to keep the most detailed
    // geometry and harvest textures in the current meadow's local space.
    public sealed partial class Archipelago
    {
        public const float Tide=-.78f;
        static readonly string[] Trees={"pine","palm","cherry","cypress","mangrove","snowpine","cactus","ash","goldoak"};
        static readonly string[] Buildings={"mill","glasshouse","pagoda","observatory","derrick","bellhouse","pyramid","furnace","palace"};
        public static string Tree(int p) => Trees[p/6];
        readonly Transform ocean,launch,wake,packet,foam,outboard,drive3,drive4;
        float steer,prevCourse,spin;
        readonly Transform[] gates=new Transform[4], pennants=new Transform[Route.Regions];
        readonly Transform spar;
        float homeTime;
        readonly Transform[] islands=new Transform[Route.Stops],details=new Transform[Route.Stops],lanterns=new Transform[Route.Stops];
        static readonly Mesh[] shores=new Mesh[Route.Stops];
        Voyage game;
        public static Vector3 Rim(Coastline c,float a,float inset) =>
            new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(c.Radius(a)-inset);

        public static Mesh Shore(int p)
        {
            if(shores[p]) return shores[p];
            var c=Coastline.At(p);
            Mesh mesh=Object.Instantiate(Get("ground"));
            mesh.name=Route.Ports[p]+" coast";
            var v=mesh.vertices;
            var colors=mesh.colors32;
            var tint=RGB(new[]{"7e9c51","629778","a0c563","55989b","8aa354","92cbc6","c3b662","8c8059","bdad4d"}[p/6]);
            for(int i=0;i<v.Length;i++)
            {
                float x=v[i].x,z=v[i].z,r=Mathf.Sqrt(x*x+z*z);
                if(r<=1.23f) colors[i]=tint*(.76f+.24f*colors[i].g/184f);
                if(r<1e-5f) continue;
                float radius=c.Radius(Mathf.Atan2(z,x));
                float mult=r<=1 ? radius : (radius+r-1)/r;
                v[i].x*=mult; v[i].z*=mult;
            }
            mesh.vertices=v; mesh.colors32=colors; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh.UploadMeshData(true); shores[p]=mesh;
            return mesh;
        }
        public static Transform Landmarks(Transform parent,int p,out Transform mill,bool full)
        {
            var c=Coastline.At(p);
            float side=p%2==1 ? -1:1;
            var house=Place(parent,"lighthouse",new Vector3(c.TowerX,-.06f,c.Mid+4.75f),1.04f,side*14,null,full);
            mill=Place(parent,Buildings[p/6],new Vector3(c.MillX,0,c.MillZ),.84f+p/6*.032f,-side*21,null,full);
            Place(parent,"pier",new Vector3(0,.055f,Coastline.Pier-c.Mid),1,0,null,full);
            Place(parent,"flag",new Vector3(-1.13f,.08f,Coastline.Pier+1.74f-c.Mid),1.4f,155,null,full);
            int index=0;
            foreach(var trunk in c.Trees)
            {
                int seed=index++*127+p;
                Place(parent,p<6 && seed%3==0 ? "oak":Tree(p),new Vector3(trunk.x,0,trunk.z),1.1f+.32f*Mathf.Sin(seed),seed%360,null,full);
            }
            return house;
        }
        public Archipelago()
        {
            ocean=new GameObject("The Windwick archipelago").transform;
            Place(ocean,"water",new Vector3(600,Tide,400),2600,0,Sea,false);
            launch=Place(ocean,"launch",Vector3.zero);
            mail=Place(launch,"mailcase",new Vector3(-.398f,.691f,-1.852f),.94f);
            for(int j=0;j<pod.Length;j++) {
                pod[j]=Place(ocean,"porpoise",Vector3.zero,1-j*.095f,0,null,false);
                spray[j]=Place(ocean,"foamRing",Vector3.zero,1,0,null,false);
            }
            spar=Place(launch,"yardarm",Vector3.zero);
            for(int j=0;j<pennants.Length;j++) pennants[j]=Place(spar,"signal"+j,new Vector3(.218f*(j-4),2.89f,-.868f),1,0,null,false);
            outboard=Place(launch,"outboard",new Vector3(0,0,-2.749f));
            drive3=Place(outboard,"prop3",new Vector3(0,-.293f,-.359f));
            drive4=Place(outboard,"prop4",drive3.localPosition);
            wake=Place(ocean,"wake",Vector3.zero,1,0,null,false);
            for(int i=0;i<gates.Length;i++) {
                gates[i]=Place(ocean,i%2==0 ? "portBuoy" : "starboardBuoy",Vector3.zero,1,0,null,false);
                Place(gates[i],"orb",Vector3.up*1.82f,.31f,0,Glow,false);
            }
            packet=Place(ocean,"packet",Vector3.zero);
            foam=Place(packet,"wake",Vector3.zero,2.83f,0,null,false);
            for(int i=0;i<Route.Stops;i++)
            {
                var c=Coastline.At(i);
                islands[i]=Place(ocean,Route.Ports[i],new Vector3(c.CX,0,c.CZ),1,0,null,false,Shore(i));
                islands[i].gameObject.SetActive(false);
            }
        }
        void Populate(int i)
        {
            var c=Coastline.At(i);
            var root=details[i]=new GameObject("Shoreline").transform;
            root.SetParent(islands[i],false);
            var house=Landmarks(root,i,out var mill,false);
            if(i<6) Place(mill,"sails",new Vector3(0,6.75f,-2.17f),1,0,null,false);
            lanterns[i]=Place(house,"orb",new Vector3(-1.65f,12.15f,.48f),3,0,Glow,false);
            var press=new Vector3(Voyage.PressX,.038f,Voyage.PressZ-c.Mid);
            Place(root,"press",press,1,-122,Enamel,false);
            Place(root,"yardPad",press-Vector3.up*.038f,1,58,null,false);
            Place(root,"baleRack",new Vector3(-6.4f,0,-3.94f-c.Mid),1,58,null,false);
            for(int j=0;j<6;j++)
                Place(root,"paver",new Vector3(0,-.032f,-4.35f-.84f*j-c.Mid),1,0,null,false);
            Place(root,"flag",new Vector3(Voyage.PressX-1.0f,0,Voyage.PressZ+.99f-c.Mid),1.34f,-35,null,false);
        }
        int nearPort=-1, visibilityMode=-1;
        Vector3 lastBoat;
        readonly Meadow.Approach preview=new Meadow.Approach();
        void Preview(int nearest)
        {
            if(nearest==nearPort) return;
            nearPort=nearest;
            if(nearest<0) preview.Hide();
            else preview.Show(game,nearest,details[nearest]);
        }
        public void Anchor(Voyage g)
        {
            game=g; visibilityMode=-1; Preview(-1); nextLeap=g.Metres+42; diveStart=-200; prevCourse=g.Course; steer=0;
            ocean.position=new Vector3(-g.Coast.CX,0,g.Coast.Mid-g.Coast.CZ);
        }
        public Vector3 At(float x,float z) => ocean.position+new Vector3(x,Tide,z);
        public Vector3 Boat => game.Afloat ? At(game.BoatX,game.BoatZ) : new Vector3(0,Tide,Coastline.Berth);
        public Vector3 Packet => packet.position;
        public void Homecoming(bool active,float t,float dt)
        {
            packet.gameObject.SetActive(active);
            if(!active) { homeTime=0; return; }
            homeTime=Mathf.Min(1,homeTime+dt*.085f);
            float approach=(1-homeTime)*(1-homeTime);
            packet.position=new Vector3(9+2*approach,Tide+.086f*Mathf.Sin(t*1.18f),-20.2f-13*approach);
            packet.rotation=Quaternion.Euler(Mathf.Sin(t)*.52f,-6,1.41f*Mathf.Sin(t*.91f));
            foam.gameObject.SetActive(approach>.023f);
            foam.localScale=new Vector3(2.79f,1,1.87f+2*approach);
        }
        void Channel(float t,bool chart)
        {
            for(int i=0;i<gates.Length;i++)
            {
                var port=i<2 ? game.Port : game.Destination;
                var c=Coastline.At(port);
                var position=At(c.CX+(i%2==0 ? -6.45f : 6.45f),c.DockZ-3.8f);
                bool visible=!chart && (i<2 || game.Port!=port) && (position-Boat).sqrMagnitude<145*145;
                var tr=gates[i];
                tr.gameObject.SetActive(visible);
                if(!visible) continue;
                tr.position=position+Vector3.up*(.085f*Mathf.Sin(t*1.81f+i*3.2f));
                tr.rotation=Quaternion.Euler(4*Mathf.Sin(t*1.43f+i),0,5*Mathf.Sin(t*1.66f-i));
            }
        }
        public void Draw(float t,bool chart,bool world,int previewHull,bool eco)
        {
            Paint(previewHull>=0 ? previewHull : game.Hull);
            mail.gameObject.SetActive(game.Parcel>=0);
            Channel(t,chart || previewHull>=0);
            Porpoises(chart || eco || previewHull>=0);
            float speed=game.Afloat ? Mathf.Clamp01(game.Speed/20) : 0;
            launch.position=Boat+Vector3.up*(.042f*Mathf.Sin(2.1f*t));
            float yaw=game.Afloat ? game.Course : 180;
            launch.rotation=Quaternion.Euler(-speed*5+1.2f*Mathf.Sin(1.3f*t),yaw,2.6f*Mathf.Cos(1.4f*t));
            float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
            bool flags=false;
            for(int j=0;j<pennants.Length;j++) {
                bool earned=game.Pennant(j);
                if(pennants[j].gameObject.activeSelf!=earned) pennants[j].gameObject.SetActive(earned);
                if(!earned) continue;
                flags=true;
                pennants[j].localRotation=Quaternion.Euler(9*Mathf.Sin(t*6+j*.93f)+32*speed,0,4*Mathf.Sin(t*3+j*.7f));
            }
            if(spar.gameObject.activeSelf!=flags) spar.gameObject.SetActive(flags);
            float rudder=game.Afloat && dt>.0001f ? Mathf.Clamp(Mathf.DeltaAngle(prevCourse,yaw)/dt*.32f,-31,31) : 0;
            prevCourse=yaw;
            steer=Mathf.Lerp(steer,rudder,1-Mathf.Exp(-11*dt));
            outboard.localRotation=Quaternion.Euler(0,steer,0);
            bool upgraded=game.On(Voyage.Kit.Propeller);
            drive4.gameObject.SetActive(upgraded); drive3.gameObject.SetActive(!upgraded);
            spin=Mathf.Repeat(spin+game.Speed*131*dt,360);
            (upgraded ? drive4 : drive3).localRotation=Quaternion.Euler(0,0,spin);
            wake.gameObject.SetActive(speed>.06f && !chart && previewHull<0);
            wake.position=Boat; wake.rotation=Quaternion.Euler(0,yaw,0);
            wake.localScale=new Vector3(1,1,.4f+speed*.88f+Mathf.Sin(7*t)*.06f);
            // The world relative to the pier is fixed during field play and
            // while the chart is open. Only the boat can move between cells.
            int mode=world ? 2 : chart ? 1 : 0;
            var here=Boat;
            if(mode==visibilityMode && (lastBoat-here).sqrMagnitude<.25f) return;
            lastBoat=here; visibilityMode=mode;
            float closest=138*138;
            int nearest=-1;
            for(int i=0;i<islands.Length;i++)
            {
                float dist=(islands[i].position-here).sqrMagnitude;
                if(i!=game.Port && game.Afloat && dist<closest && !chart) { nearest=i; closest=dist; }
                bool show=world || i!=game.Port && !chart && dist<305*305;
                if(islands[i].gameObject.activeSelf!=show) islands[i].gameObject.SetActive(show);
                if(!show) continue;
                bool high=!world || dist<245*245;
                if(!details[i] && !high) continue;
                if(!details[i]) Populate(i);
                if(details[i].gameObject.activeSelf!=high) details[i].gameObject.SetActive(high);
                if(high) lanterns[i].gameObject.SetActive(game.Powered(i));
            }
            Preview(nearest);
        }
    }
}
