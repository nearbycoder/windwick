using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed class Harbor
    {
        readonly Transform root, sails, bee, beacon, lamp, press, cart, post;
        readonly Transform[] pins, birds=new Transform[6], butterflies=new Transform[10];
        readonly Meadow meadow;
        readonly Light sun;
        readonly Voyage game;
        readonly System.Random rng;
        readonly Debris[] bits=new Debris[112];
        int cursor, bursts;
        struct Debris
        {
            public Transform Tr;
            public float Age;
            public Vector3 Position, Velocity;
            public bool Collect;
        }
        float Rand(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
        Transform Add(string name,float x,float z,float yaw=0,float size=1,float y=0,bool shade=true)
        {
            var tr=Place(root,name,new Vector3(x,y,z),size,yaw,null,shade);
            if(name=="cloud" || name=="islet" || name=="cliff" || name=="cottage" || name=="bee" ||
               name=="chaff" || name=="gull" || name=="butterfly" ||
               Mathf.Abs(x)>game.Half+8 || z>game.Length+11 || z< -10)
                tr.gameObject.layer=9;
            return tr;
        }
        Transform Halo(Transform tr,Vector3 pos,float radius) => Place(tr,"orb",pos,radius,0,Glow,false);

        public Harbor(Voyage g,bool light)
        {
            game=g;
            rng=new System.Random(891+g.Port*37+g.Season);
            root=new GameObject("Windwick / "+g.Title).transform;
            int p=g.Region;
            pins=new Transform[g.Pins.Length];

            string shrub=new[]{"bush","fern","azalea","lavender","driftwood","ice","agave","basalt","rose"}[p];
            Vector3 sunDir=new Vector3(-.58f,p==2 ? .52f : .87f,-.38f).normalized;
            sun=new GameObject("Afternoon").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.LookRotation(-sunDir);
            sun.shadows=light ? LightShadows.None : LightShadows.Soft;
            sun.shadowBias=.15f; sun.shadowNormalBias=.38f; sun.shadowStrength=.83f;
            RenderSettings.sun=sun; RenderSettings.skybox=Sky;
            Shader.SetGlobalVector("_Sun",sunDir);
            Shader.SetGlobalColor("_Haze",RGB(new[]{"c5edf3","aff3e5","fee0dc","adadf4","e7cdb9","dceefc","ffe2bb","fdaf85","ffd8a0"}[p]));
            Shader.SetGlobalColor("_Zenith",RGB(new[]{"258bd7","1686c6","576fbc","272069","6291b3","5091de","4e92c6","78385d","3968ae"}[p]));
            float w=g.Half, l=g.Length;
            var land=Place(root,"Coast",new Vector3(0,0,l*.5f),1,0,null,false,Archipelago.Shore(g.Port));
            var house=Archipelago.Landmarks(land,g.Port,out var mill,true);
            beacon=Halo(house,new Vector3(-1.65f,12.15f,.48f),2.45f);
            if(p==0) sails=Place(mill,"sails",new Vector3(0,6.75f,-2.17f));
            cart=Add("cart",2,-1,0,.78f);
            post=Add("post",0,0,0,1.26f);
            press=Add("press",Voyage.PressX,Voyage.PressZ,-122);
            var relay=Add("relay",0,g.LampZ);
            lamp=Halo(relay,new Vector3(0,1.68f,0),1.34f);
            Add("flag",Voyage.PressX-1.4f,Voyage.PressZ-.42f,-35,1.8f);
            Add("flag",2.1f,l+2.65f,25,1.36f);
            for(int i=0;i<pins.Length;i++)
            {
                int j=g.Pins[i];
                pins[i]=Add("contact",g.BedX(j),g.BedZ(j),0,1.45f,1.21f);
                Halo(pins[i],Vector3.zero,.26f);
            }
            // Scatter along the actual coves, leaving a lane at the pier
            // and breathing room around both skyline buildings.
            int patches=(int)((w+l*.5f+10)*1.4f);
            for(int i=0;i<patches;i++)
            {
                float a=(i+Rand(-.31f,.31f))*Mathf.PI*2/patches;
                var rim=Archipelago.Rim(g.Coast,a,Rand(1.2f,3.7f))+land.position;
                if(rim.z<0 && Mathf.Abs(rim.x)<5.6f) continue;
                if((rim-mill.position).sqrMagnitude<13 || (rim-house.position).sqrMagnitude<10) continue;
                if(rng.Next(3)>0) Add(shrub,rim.x+.38f,rim.z+.45f,Rand(0,360),Rand(.62f,1.28f));
                for(int j=0;j<(light?1:3);j++)
                {
                    var v=Archipelago.Rim(g.Coast,a+.018f*j,Rand(.75f,4.15f))+land.position;
                    Add("stone",v.x,v.z,Rand(0,360),Rand(.45f,1.5f),-.08f);
                    Add("bouquet",v.x-.38f,v.z-.45f,Rand(0,360),Rand(.71f,1.19f));
                }
            }
            for(int j=0;j<6;j++) {
                Add("paver",0,-4.35f-.84f*j,Rand(-5,5),1,-.032f);
                if(j%2==0) Add("bouquet",1.3f,-4.41f-.84f*j,Rand(0,360),1.1f);
            }
            for(int j=-3;j<=3;j++)
            for(int k=0;k<3;k++)
            {
                Add("paver",j*1.27f,-(1.86f+k*.85f),Rand(-3,3),Rand(.95f,1.03f),-.032f);
                Add("paver",j*1.26f,l+1.25f+k*.85f,Rand(-4,4),.99f,-.035f);
            }
            for(int i=0;i<19;i++)
            {
                float a=i*Mathf.PI*2/19, dx=Mathf.Sin(a), dz=Mathf.Cos(a);
                Add("cloud",dx*Rand(56,101),dz*Rand(56,101)+l*.5f,i*360f/19,Rand(1.5f,4.8f),Rand(22,38),false);
                if(i%2==0) Add("cloud",dx*80,dz*80,i*360f/19+10,Rand(.8f,2.4f),Rand(37,54),false);
            }

            for(int i=0;i<birds.Length;i++) birds[i]=Add("gull",0,0,0,1,0,false);
            for(int i=0;i<butterflies.Length;i++) butterflies[i]=Add("butterfly",0,0,0,1,0,false);
            bee=Add("bee",0,0,0,.87f,1.62f,false);
            for(int i=0;i<bits.Length;i++)
            {
                var tr=Add("chaff",0,0,0,1,0,false);
                tr.gameObject.SetActive(false);
                bits[i].Tr=tr;
            }
            meadow=new Meadow(root,g,light);
            g.Changed=Changed;
        }

        void Changed(int i,Bed b)
        {
            meadow.Mark(i,b);
            if(bursts>=24 || (Mathf.Abs(game.X-game.BedX(i))<.14f && Mathf.Abs(game.Z-game.BedZ(i))<.14f)) return;
            int count=b==Bed.Loose ? 3 : 1;
            bursts+=count;
            for(int j=0;j<count;j++)
            {
                ref Debris bit=ref bits[cursor++%bits.Length];
                bit.Age=0; bit.Collect=b==Bed.Packed;
                bit.Tr.gameObject.SetActive(true);
                bit.Position=new Vector3(game.BedX(i)+Rand(-.12f,.12f),bit.Collect ? .16f : Rand(.21f,.54f),game.BedZ(i));
                bit.Velocity=new Vector3(Rand(-1.35f,1.35f),Rand(1.3f,3.7f),Rand(-1.5f,1.5f));
                bit.Tr.rotation=Random.rotationUniform;
            }
        }

        public void Animate(float t, float dt, Camera view, Vector3 nozzle,bool world)
        {
            if(root.gameObject.activeSelf==world) root.gameObject.SetActive(!world);
            if(world) return;
            meadow.Flush(); bursts=0;
            Shader.SetGlobalVector("_Wind",new Vector4(game.Gust>0 ? 2.6f : 1,0,0,0));
            cart.gameObject.SetActive(!game.Afloat && game.Level(Module.Rover)>0);
            cart.position=new Vector3(game.RoverX,0,game.RoverZ);
            var follow=new Vector3(game.X-game.RoverX,0,game.Z-game.RoverZ);
            if(follow.sqrMagnitude>.01f) cart.rotation=Quaternion.LookRotation(follow);
            post.gameObject.SetActive(game.PostUp);
            post.position=new Vector3(game.PostX,0,game.PostZ);
            if(sails) sails.localRotation=Quaternion.Euler(0,0,-t*19);
            lamp.gameObject.SetActive(game.Ready);
            beacon.gameObject.SetActive(game.Lit);
            beacon.localScale=Vector3.one*(3.3f+Mathf.Sin(t*4)*.55f);
            for(int i=0;i<pins.Length;i++)
            {
                var tr=pins[i]; int j=game.Pins[i];
                tr.gameObject.SetActive(game.State(j)<Bed.Packed);
                tr.localPosition=new Vector3(game.BedX(j),1.27f+.12f*Mathf.Sin(t*2.7f+i),game.BedZ(j));
                tr.rotation=Quaternion.Euler(0,t*76,0);
            }
            for(int i=0;i<birds.Length;i++)
            {
                float a=.18f*t+i*.43f;
                var tr=birds[i];
                tr.position=new Vector3(Mathf.Sin(a)*(22+i),9+i*1.6f+Mathf.Sin(t+i),game.Length*.58f+Mathf.Cos(a)*(25+i));
                tr.rotation=Quaternion.Euler(0,90+a*Mathf.Rad2Deg,-13);
                tr.localScale=new Vector3(.84f,.65f+Mathf.Sin(4*t+i)*.58f,.84f);
            }
            for(int i=0;i<butterflies.Length;i++)
            {
                var tr=butterflies[i];
                float a=t*.56f+i*35;
                tr.position=new Vector3(game.Half*.86f*Mathf.Sin(i*3.72f)+Mathf.Sin(a)*1.8f,1.18f+.37f*Mathf.Sin(a*3.75f),game.Length*(.07f+i*.093f)+Mathf.Cos(a)*2.4f);
                Vector3 away=tr.position-view.transform.position;
                if(away.sqrMagnitude<2.25f) tr.position+=Vector3.up*(1.65f-away.magnitude);
                tr.localScale=new Vector3(.74f,.96f+Mathf.Sin(19*t+i)*.94f,.74f);
                tr.rotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+90,12);
            }
            bee.gameObject.SetActive(!game.Afloat && game.Level(Module.Bee)>0);
            if(bee.gameObject.activeSelf)
            {
                Vector3 owner=new Vector3(game.X,1.54f,game.Z);
                var target=owner+Quaternion.Euler(0,game.Heading,0)*new Vector3(-1.92f,-.02f+.13f*Mathf.Sin(4*t),2.08f);
                if(game.Transit>0) target=new Vector3(Voyage.PressX,2.62f,Voyage.PressZ);
                bee.position=Vector3.Lerp(bee.position,target,1-Mathf.Exp(-dt*6));
                Vector3 offset=bee.position-owner;
                if(offset.sqrMagnitude<2.56f) bee.position=owner+offset.normalized*1.6f;
                bee.rotation=Quaternion.Euler(Mathf.Sin(t*3)*7,game.Heading+22,Mathf.Cos(t*3.6f)*8);
            }
            for(int i=0;i<bits.Length;i++)
            {
                ref Debris b=ref bits[i];
                if(!b.Tr.gameObject.activeSelf) continue;
                b.Age+=dt; float f=b.Age/(b.Collect ? .32f : .54f);
                if(f>=1) { b.Tr.gameObject.SetActive(false); continue; }
                b.Tr.position=b.Collect ? Vector3.Lerp(b.Position,nozzle,f*f)+Vector3.up*(.36f*Mathf.Sin(f*Mathf.PI)) :
                    b.Position+b.Velocity*b.Age-Vector3.up*(7.5f*b.Age*b.Age);
                b.Tr.Rotate(323*dt,214*dt,500*dt);
                b.Tr.localScale=Vector3.one*(1.12f-f*.75f);
            }
        }
        public void Release()
        {
            game.Changed=null; meadow.Release(); Object.Destroy(sun.gameObject);
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
    }
}
