using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed class Harbor
    {
        readonly Transform root, sails, bee, beacon, ray, lamp, press, cart, post;
        readonly Transform[] tickets=new Transform[3], pins, birds=new Transform[6], butterflies=new Transform[10];
        readonly Meadow meadow;
        readonly Light sun;
        readonly Color haze,zenith;
        readonly Color amber=RGB("ffbd86"),dusk=RGB("7286ae"),indigo=RGB("152951");
        float lastHour=-1;
        public static float Hour(float seconds) => Mathf.Repeat(10.5f+seconds/50,24);
        public void SetSky(float hour) {
            if(Mathf.Abs(hour-lastHour)<.004f) return;
            lastHour=hour;
            float angle=(hour-12)*Mathf.PI/12;
            float altitude=Mathf.Cos(angle);
            float twilight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.72f,.06f,altitude));
            float warm=1-Mathf.SmoothStep(0,1,Mathf.Abs(altitude)*2.26f);
            var direction=new Vector3(Mathf.Sin(angle),Mathf.Max(.18f,altitude)+twilight*.42f,-.44f+twilight*.18f).normalized;
            sun.transform.rotation=Quaternion.LookRotation(-direction);
            sun.shadowStrength=.82f-.45f*twilight;
            Shader.SetGlobalVector("_Sun",direction);
            Shader.SetGlobalVector("_LightCycle",new Vector4(twilight,warm,0,0));
            Shader.SetGlobalColor("_Haze",Color.Lerp(Color.Lerp(haze,amber,warm*.86f),dusk,twilight));
            Shader.SetGlobalColor("_Zenith",Color.Lerp(zenith,indigo,twilight+.34f*warm));
        }
        readonly Voyage game;
        readonly System.Random rng;
        readonly Debris[] bits;
        int cursor, bursts;
        readonly Transform[] wheels=new Transform[4], fans=new Transform[4];
        Vector3 flightStart;
        float tripTime,beamTime;
        readonly Transform brush,upperRoll,lowerRoll,brick,feedA,feedB,shipment;
        float portableTime;
        float compress,runBrush;
        const int Transfer=3,ToPost=4;
        struct Debris
        {
            public Transform Tr;
            public float Age;
            public Vector3 Position, Velocity;
            public bool Collect;
            public int Target,Cell;
            public float Duration;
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
            game=g; bits=new Debris[light?62:124];
            rng=new System.Random(891+g.Port*37+g.Season);
            root=new GameObject("Windwick / "+g.Title).transform;
            int p=g.Region;
            pins=new Transform[g.Pins.Length];

            string shrub=new[]{"bush","fern","azalea","lavender","driftwood","ice","agave","basalt","rose"}[p];
            sun=new GameObject("Afternoon").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=light ? LightShadows.None : LightShadows.Soft;
            sun.shadowBias=.15f; sun.shadowNormalBias=.38f; sun.shadowStrength=.83f;
            RenderSettings.sun=sun; RenderSettings.skybox=Sky;
            haze=RGB(new[]{"c5edf3","aff3e5","fee0dc","adadf4","e7cdb9","dceefc","ffe2bb","fdaf85","ffd8a0"}[p]);
            zenith=RGB(new[]{"258bd7","1686c6","576fbc","272069","6291b3","5091de","4e92c6","78385d","3968ae"}[p]);
            SetSky(Hour(g.Time));
            float w=g.Half, l=g.Length;
            var land=Place(root,"Coast",new Vector3(0,0,l*.5f),1,0,Lawn,false,Archipelago.Shore(g.Port));
            var house=Archipelago.Landmarks(land,g.Port,out var mill,true);
            beacon=Halo(house,new Vector3(-1.65f,12.15f,.48f),2.45f);
            ray=Place(house,"lampBeam",beacon.localPosition,1,0,Beam,false);
            if(p==0) sails=Place(mill,"sails",new Vector3(0,6.75f,-2.17f));
            cart=Add("cart",2,-1,0,.78f);
            for(int j=0;j<4;j++) wheels[j]=Place(cart,j%2==0?"cartL":"cartR",
                new Vector3(j%2==0?-.449f:.449f,.1945f,j<2?-.320f:.255f));
            brush=Place(cart,"cartBrush",new Vector3(0,.167f,.554f));
            post=Add("fieldBaler",0,0);
            feedA=Place(post,"fieldDrum",new Vector3(0,.407f,-.262f));
            feedB=Place(post,"fieldDrum",new Vector3(0,.624f,-.262f));
            Add("jobBoard",Voyage.BoardX,Voyage.BoardZ,123);
            shipment=Add("consignment",Voyage.BoardX+.91f,Voyage.BoardZ+1.15f,105);
            press=Place(root,"press",new Vector3(Voyage.PressX,.038f,Voyage.PressZ),1,-122,Enamel);
            Add("yardPad",Voyage.PressX,Voyage.PressZ,58);
            Add("baleRack",-6.4f,-3.94f,58);
            brick=Place(press,"fuelBale",Vector3.zero);
            brick.gameObject.SetActive(false);
            Add("bollard",.88f,Coastline.Pier-.05f,90,.92f,.063f);
            WireYard();
            upperRoll=Place(press,"pressRoll",new Vector3(0,1.107f,-.832f));
            lowerRoll=Place(press,"pressRoll",new Vector3(0,.677f,-.832f));
            var relay=Add("relay",0,g.LampZ);
            lamp=Halo(relay,new Vector3(0,1.68f,0),1.34f);
            Add("flag",Voyage.PressX-1.0f,Voyage.PressZ+.99f,-35,1.34f);
            Add("flag",2.1f,l+2.65f,25,1.36f);
            for(int i=0;i<pins.Length;i++)
            {
                int j=g.Pins[i];
                pins[i]=Add("contact",g.BedX(j),g.BedZ(j),0,1.45f,1.21f);
                Halo(pins[i],Vector3.zero,.26f);
            }
            for(int i=0;i<3;i++) {
                int j=g.Coast.Stubs[i];
                tickets[i]=Add("oldTicket",g.BedX(j),g.BedZ(j),0,.92f,.96f,false);
                tickets[i].gameObject.layer=9;
            }
            // Scatter along the actual coves, leaving a lane at the pier
            // and breathing room around both skyline buildings.
            int patches=(int)((w+l*.5f+10)*1.4f);
            for(int i=0;i<patches;i++)
            {
                float a=(i+Rand(-.31f,.31f))*Mathf.PI*2/patches;
                var rim=Archipelago.Rim(g.Coast,a,Rand(1.2f,3.7f))+land.position;
                if(rim.z<0 && rim.x> -8 && rim.x<5.6f) continue;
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
                if(j>=-1 && j<=1) Add("paver",j*1.22f,-(1.86f+k*.85f),Rand(-4,4),Rand(.95f,1.03f),-.042f);
                Add("paver",j*1.26f,l+1.25f+k*.85f,Rand(-4,4),.99f,-.035f);
            }

            for(int i=0;i<birds.Length;i++) birds[i]=Add("gull",0,0,0,1,0,false);
            for(int i=0;i<butterflies.Length;i++) butterflies[i]=Add("butterfly",0,0,0,1,0,false);
            bee=Add("bee",0,0,0,.87f,1.62f,false);
            Place(bee,"beePod",Vector3.forward*.016f);
            for(int i=0;i<4;i++) fans[i]=Place(bee,"beeRotor",
                new Vector3(i%2==0 ? -.354f : .354f,.117f,i<2 ? -.214f : .214f));
            for(int i=0;i<bits.Length;i++)
            {
                var tr=Add("chaff",0,0,0,1,0,false);
                tr.gameObject.SetActive(false);
                bits[i].Tr=tr;
            }
            meadow=new Meadow(root,g,light);
            g.Changed=Changed; g.Delivered=Discharge;
        }

        // Follow the west headland to the relay. Skip the mill and leave the
        // planting mask clear. Spans share the same six-sided Blender cable.
        void WireYard()
        {
            Transform last=null;
            foreach(var p in game.Coast.Poles)
            {
                var pole=Add("utilityPole",p.x,p.z,p.yaw);
                if(!last) { last=pole; continue; }
                for(int j=-1;j<=1;j++)
                {
                    var pin=new Vector3(j*.83f,j==0 ? 5.92f : 5.52f,0);
                    var a=last.TransformPoint(pin);
                    var span=pole.TransformPoint(pin)-a;
                    var wire=Place(root,"powerLine",a,1,0,null,false);
                    wire.rotation=Quaternion.LookRotation(span);
                    wire.localScale=new Vector3(1,Mathf.Min(1.75f,span.magnitude*.043f),span.magnitude);
                }
                last=pole;
            }
        }

        // The courier discharges above the hopper. Local collections feed
        // from the front of the catcher towards the two press rollers.
        void Discharge(bool flight)
        {
            bool portable=!flight && !game.NearPress && game.PostUp && game.Distance(game.PostX,game.PostZ)<1.65f;
            if(!portable) compress=1.4f;
            else portableTime=.98f;
            if(!flight && !game.NearPress && !portable) return;
            Vector3 start=flight ? bee.position-Vector3.up*.3f :
                new Vector3(game.X,.47f,game.Z)+Quaternion.Euler(0,game.Heading,0)*Vector3.forward*.74f;
            if(flight && (start-press.position).sqrMagnitude>22) start=press.position+Vector3.up*2.47f;
            for(int j=0;j<22;j++)
            {
                ref Debris item=ref bits[cursor++%bits.Length];
                item.Tr.gameObject.SetActive(true);
                item.Age=-.017f*j;
                item.Cell=-1; item.Target=portable ? ToPost:Transfer; item.Collect=true;
                item.Duration=.42f;
                item.Position=start+Random.insideUnitSphere*.13f;
                item.Velocity=Vector3.zero;
                item.Tr.position=item.Position;
                item.Tr.localScale=Vector3.zero;
            }
        }
        void Changed(int i,Bed b,Handler handler)
        {
            meadow.Mark(i,b);
            if(handler==Handler.Rover) runBrush=.45f;
            // When both inputs are held, bend the existing spray back into
            // the intake. The same fragments must not be collected twice.
            if(b==Bed.Packed)
            {
                bool caught=false;
                for(int k=0;k<bits.Length;k++)
                {
                    ref Debris leaf=ref bits[k];
                    if(leaf.Cell!=i || leaf.Collect || !leaf.Tr.gameObject.activeSelf) continue;
                    leaf.Target=(int)handler; leaf.Collect=true; caught=true;
                    if(leaf.Age>0)
                    {
                        leaf.Position=leaf.Tr.position;
                        leaf.Velocity*=.23f;
                        leaf.Age=0;
                    }
                    leaf.Duration=.34f;
                }
                if(caught) return;
            }
            if(bursts>=24) return;
            int count=b==Bed.Growing ? 1 : b==Bed.Loose ? 3 : 2;
            bursts+=count;
            for(int j=0;j<count;j++)
            {
                ref Debris bit=ref bits[cursor++%bits.Length];
                bit.Cell=i; bit.Age=0; bit.Collect=b==Bed.Packed; bit.Target=(int)handler;
                bit.Duration=bit.Collect ? .31f : Rand(.39f,.53f);
                bit.Tr.gameObject.SetActive(true);
                bit.Position=new Vector3(game.BedX(i)+Rand(-.12f,.12f),bit.Collect ? .16f : Rand(.14f,.26f),game.BedZ(i));
                bit.Velocity=Quaternion.Euler(0,game.Heading,0)*
                    new Vector3(Rand(-1.6f,1.6f),bit.Collect ? 1.8f : Rand(2.45f,3.9f),Rand(1.3f,2.75f));
                bit.Tr.rotation=Random.rotationUniform;
            }
        }

        public void Animate(float t, float dt, Camera view, Transform machine,bool world)
        {
            if(root.gameObject.activeSelf==world) root.gameObject.SetActive(!world);
            if(world) return;
            meadow.Detail(view.transform.position,view.orthographic && view.orthographicSize>22);
            meadow.Flush(); bursts=0;
            Shader.SetGlobalVector("_Wind",new Vector4(game.Gust>0 ? 2.6f : 1,0,0,0));
            cart.gameObject.SetActive(!game.Afloat && game.Level(Module.Rover)>0);
            Vector3 next=new Vector3(game.RoverX,0,game.RoverZ);
            float advance=(next-cart.position).magnitude;
            cart.position=next;
            foreach(var wheel in wheels) wheel.Rotate(Mathf.Rad2Deg*advance/(.195f*.78f),0,0,Space.Self);
            runBrush=Mathf.Max(0,runBrush-dt);
            brush.Rotate(1350*dt*Mathf.Min(1,6*runBrush),0,0,Space.Self);
            compress=Mathf.Max(0,compress-dt);
            float speed=dt*640*Mathf.Clamp01(compress*2);
            upperRoll.Rotate(-speed,0,0,Space.Self); lowerRoll.Rotate(speed,0,0,Space.Self);
            brick.gameObject.SetActive(compress>0 && compress<1.02f);
            if(brick.gameObject.activeSelf)
            {
                float exit=Mathf.SmoothStep(0,1,(1.02f-compress)*1.6f);
                float fall=Mathf.Clamp01((.42f-compress)*3.4f);
                brick.localPosition=new Vector3(0,.89f-.12f*exit-.593f*fall*fall,.48f+1.05f*exit+.25f*fall);
                brick.localRotation=Quaternion.Euler(12*Mathf.Sin(fall*Mathf.PI),0,0);
            }
            var follow=new Vector3(game.X-game.RoverX,0,game.Z-game.RoverZ);
            if(follow.sqrMagnitude>.01f) cart.rotation=Quaternion.LookRotation(follow);
            post.gameObject.SetActive(game.PostUp);
            shipment.gameObject.SetActive(game.Paid(game.Port));
            if(game.PostUp) {
                var point=new Vector3(game.PostX,0,game.PostZ);
                if(post.position!=point) {
                    post.position=point;
                    var away=point-new Vector3(game.X,0,game.Z);
                    if(away.sqrMagnitude>.1f) post.rotation=Quaternion.LookRotation(away);
                }
                portableTime=Mathf.Max(0,portableTime-dt);
                float feed=720*dt*Mathf.Clamp01(portableTime*3);
                feedA.Rotate(-feed,0,0); feedB.Rotate(feed,0,0);
            }
            if(sails) sails.localRotation=Quaternion.Euler(0,0,-t*19);
            lamp.gameObject.SetActive(game.Ready);
            beacon.gameObject.SetActive(game.Lit);
            ray.gameObject.SetActive(game.Lit && !view.orthographic);
            if(game.Lit) {
                beamTime+=dt;
                ray.rotation=Quaternion.Euler(2,beamTime*28-118,0);
            }
            beacon.localScale=Vector3.one*(3.3f+Mathf.Sin(t*4)*.55f);
            for(int i=0;i<pins.Length;i++)
            {
                var tr=pins[i]; int j=game.Pins[i];
                tr.gameObject.SetActive(game.State(j)<Bed.Packed);
                tr.localPosition=new Vector3(game.BedX(j),1.27f+.12f*Mathf.Sin(t*2.7f+i),game.BedZ(j));
                tr.rotation=Quaternion.Euler(0,t*76,0);
            }
            for(int i=0;i<3;i++) {
                var stub=tickets[i];
                int id=game.Coast.Stubs[i];
                bool show=!game.Found(game.Port,i) && !game.Afloat && game.Distance(game.BedX(id),game.BedZ(id))<14;
                if(stub.gameObject.activeSelf!=show) stub.gameObject.SetActive(show);
                if(!show) continue;
                stub.localPosition=new Vector3(game.BedX(id),1.1f+.08f*Mathf.Sin(2*t+i),game.BedZ(id));
                stub.localRotation=Quaternion.Euler(0,view.transform.eulerAngles.y+25*Mathf.Sin(2*t+i),9);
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
                for(int j=0;j<4;j++) fans[j].Rotate(0,(j==0 || j==3 ? 1 : -1)*dt*1280,0);
                if(game.Transit>0)
                {
                    if(tripTime==0 || game.Transit>tripTime) { flightStart=bee.position; tripTime=game.Transit; }
                    float f=1-game.Transit/tripTime;
                    var chute=press.TransformPoint(new Vector3(0,1.96f,-1.36f));
                    bee.position=Vector3.Lerp(flightStart,chute,Mathf.SmoothStep(0,1,f*1.14f))
                        +Vector3.up*(Mathf.Sin(f*Mathf.PI)*3.7f);
                }
                else {
                    tripTime=0;
                    bee.position=Vector3.Lerp(bee.position,target,1-Mathf.Exp(-dt*6));
                }
                Vector3 offset=bee.position-owner;
                if(offset.sqrMagnitude<2.56f) bee.position=owner+offset.normalized*1.6f;
                Vector3 look=game.Transit>0 ? bee.position-press.position : offset;
                bee.rotation=Quaternion.Euler(Mathf.Sin(t*3)*5,Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg,Mathf.Cos(t*3.6f)*6);
            }
            for(int i=0;i<bits.Length;i++)
            {
                ref Debris b=ref bits[i];
                if(!b.Tr.gameObject.activeSelf) continue;
                b.Age+=dt; if(b.Age<0) continue;
                float f=b.Age/b.Duration;
                if(f>=1) { b.Tr.gameObject.SetActive(false); continue; }
                if(b.Collect)
                {
                    Vector3 mouth;
                    float lift=.31f;
                    if(b.Target==Transfer) {mouth=press.TransformPoint(new Vector3(0,.892f,-.832f)); lift=.47f;}
                    else if(b.Target==ToPost) {mouth=post.TransformPoint(new Vector3(0,.60f,-.28f)); lift=.4f;}
                    else if(b.Target==(int)Handler.Rover) mouth=brush.position;
                    else if(b.Target==(int)Handler.Courier) mouth=bee.position-Vector3.up*.28f;
                    else
                    {
                        float side=machine.InverseTransformPoint(b.Position).x;
                        float x=Mathf.Clamp(side,-game.Radius*.9f,game.Radius*.9f);
                        mouth=machine.TransformPoint(new Vector3(x,.096f,1.67f));
                    }
                    float arch=Mathf.Sin(f*Mathf.PI);
                    b.Tr.position=Vector3.Lerp(b.Position,mouth,f*f)+
                        (Vector3.up*lift+b.Velocity*.085f)*arch;
                }
                else {
                    b.Tr.position=b.Position+b.Velocity*(b.Age*(1-f*.32f))-
                        Vector3.up*((b.Velocity.y*.68f*b.Duration+b.Position.y-.066f)*f*f);
                }
                b.Tr.Rotate(323*dt,214*dt,500*dt);
                b.Tr.localScale=Vector3.one*(1.21f-.99f*f*f*f);
            }
        }
        public void Release()
        {
            game.Changed=null; game.Delivered=null; meadow.Release(); Object.Destroy(sun.gameObject);
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
    }
}
