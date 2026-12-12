using System;


namespace Windwick
{
    // A bed always progresses in one direction. Sell value and recovered parts
    // belong to the bed, so they cannot be earned a second time.
    public enum Bed : byte { Growing, Loose, Packed, Delivered }
    public enum Handler { Mower, Rover, Courier }
    public enum Module { Head, Satchel, Fan, Bee, Rover, Dynamo }
    public struct Controls
    {
        public float X, Z, Heading;
        public bool Trim, Pull, Run, Interact, Send, Pace;
    }
    public sealed partial class Voyage
    {
        public const float TransitMax=4.25f;
        public const float Pitch = .43f, Tick = 1f / 50;
        public const float PressX = -3.9f, PressZ = -2.35f;
        public const int Stages=Route.Stops;
        public const float Reservoir=32;
        public int Region => Port/Route.Legs;
        public int Leg => Port%Route.Legs;
        public string Title => Route.Ports[Port];
        public int Variety => Route.Variety(Port);
        public int Quota {get; private set;}
        public int SpecialtySold {get; private set;}
        public int SpecialtyBag {get; private set;}
        public int Port {get; private set;}
        public int Season {get; private set;}
        public int Width => Route.Width(Port);
        public int Depth => Route.Depth(Port);
        public float Half => Width * Pitch * .5f;
        public float Length => Depth * Pitch;
        public float LampZ => Length + 1.9f;
        public int Count => Coast.Beds;
        public int Cells => Width*Depth;
        public Coastline Coast => Coastline.At(Port);
        public bool Planted(int i) => Coast.Soil[i];
        public int Goal => Route.Goal(Port);
        public float RoverX {get; private set;}
        public float RoverZ {get; private set;}
        public float PostX {get; private set;}
        public float PostZ {get; private set;}
        public bool PostUp {get; private set;}
        public const float BoardX=3.66f,BoardZ=-3.48f;
        public bool AtOrders => Distance(BoardX,BoardZ)<2.32f;
        public bool PlacePost()
        {
            if(level[5]<2 || Afloat || NearDock) return false;
            // Search the operator's left shoulder first. Keep the intake within
            // unloading range and leave the pier and service lane unobstructed.
            for(int i=0;i<8;i++) {
                double a=(Heading-90+(i%2==0 ? 1 : -1)*((i+1)/2)*45)*Math.PI/180;
                float x=X+1.41f*(float)Math.Sin(a),z=Z+1.41f*(float)Math.Cos(a);
                if(z<-.5f || z>Length+.5f || !Coast.Walkable(x,z) || Coast.Edge(x,z-Coast.Mid)>-1.3f) continue;
                PostX=x; PostZ=z; PostUp=true;
                return true;
            }
            return false;
        }
        public float X {get; private set;}
        public float Z {get; private set;}
        public float Heading {get; private set;}
        public int Cash {get; private set;}
        public int Sold {get; private set;}
        public int Packed {get; private set;}
        public int Bag => Packed-manifest;
        // Only a full bag qualifies for the full-load color and bonus.
        public static int GaugeStep(int count,int capacity) =>
            count<=0 ? 0 : count>=capacity ? 50 : Math.Max(1,Math.Min(49,(int)((50L*count+capacity/2)/capacity)));
        public int PackedValue {get; private set;}
        public int BagWorth => bagTokens+(Bag==Capacity ? bagTokens/5 : 0);
        public int FlightWorth {
            get {
                int value=PackedValue-bagTokens;
                return value+(manifest>0 && manifest==flightCapacity ? value/5 : 0);
            }
        }
        int bagTokens;
        public int Loose {get; private set;}
        public int Cut => Sold + Packed + Loose;
        public int Contacts {get; private set;}
        public long Ticks {get; private set;}
        public float Time => Ticks/50f;
        public float Gust {get; private set;}
        public float Transit {get; private set;}
        public int LifetimeSold {get; private set;}
        public int Turnovers {get; private set;}
        public bool Lit {get; private set;}
        public bool HarvestReady => Sold >= Goal && Contacts == Pins.Length && SpecialtySold>=Quota;
        public bool Ready => HarvestReady && Equipped;
        public bool Won => Lights==Stages;
        public bool NearPress => Distance(PressX, PressZ) <= 2.8f;
        public bool NearLight => Distance(0,LampZ) <= 2.5f;
        public int[] Pins {get; private set;}
        public Action<int,Bed,Handler> Changed;
        public Action<bool> Delivered;
        public const float DeckCenter=1.55f, DeckDepth=.425f;
        public Action<string> Notice;
        float work, rover, active;
        Bed[] field;
        byte[] breed,nap;
        public bool AgainstGrain(int i) => (nap[i/8] & (1<<(i%8)))!=0;
        bool[] split;
        public bool Split(int i) => split[i];
        int manifest, flightCapacity;
        public int InFlight => manifest;
        int[] cargo;
        float stroke, vacuum, bee, windCharge;
        public float Charge => windCharge;
        public float WorkFraction => work/Reservoir;
        public float WalkingSpeed => 4.25f*TravelScale;
        float TravelScale => (Gust>0 ? 1.27f : 1)*(1+.39f*Rise(level[5],24));
        public Bed State(int i) => field[i];
        public int Breed(int i) => breed[i];
        public float BedX(int i) => (i%Width + .5f) * Pitch - Half;
        public float BedZ(int i) => (i/Width + .5f) * Pitch;
        public int Value(int i) => (1 + Region + Math.Min(2,Port)) * (breed[i]==2 ? 4 : breed[i]==1 ? 2 : 1);
        public float Distance(float x,float z) => (float)Math.Sqrt((x-X)*(x-X)+(z-Z)*(z-Z));
        public Voyage() { Land(0); }
        Voyage(int port,int season) { Season=season; Land(port); }
        void Land(int port)
        {
            Port = port;
            field = new Bed[Cells];
            nap=new byte[(Cells+7)/8];
            breed = new byte[Cells]; split=new bool[Cells]; manifest=flightCapacity=0;
            cargo = new int[Cells];
            UpdateMotor();
            work=Reservoir; rover=active=0;
            RoverX=2; RoverZ=-1; PostUp=false; Special=false;
            Quota=SpecialtySold=SpecialtyBag=OrderSold=OrderPacked=0;
            Packed = PackedValue = bagTokens = Sold = Loose = Contacts = 0;
            X = 0; Z = -1.24f; Heading = 0;
            stroke = vacuum = bee = Transit = Gust = windCharge = 0;
            Lit = false;
            var rng = new Random(715 + Port*911 + Season*73);
            Pins = new[]{(Depth/4)*Width + Width/4, (Depth/2)*Width+4*Width/5, (Depth*4/5)*Width+Width*2/5};
            if(Route.PinCount(Port)==5) Pins=new[]{Pins[0],Pins[1],Pins[2],Width*(Depth/3)+Width/2,Width*(3*Depth/4)+Width/6};
            for (int j=0;j<Pins.Length;j++)
            {
                Pins[j] += rng.Next(-3,4) + rng.Next(-3,4)*Width;
                while(!Planted(Pins[j])) Pins[j]+=Pins[j]%Width<Width/2 ? 1 : -1;
            }
            for (int i=0;i<Cells;i++)
            {
                if(!Planted(i)) continue;
                float x=BedX(i), z=BedZ(i);
                breed[i]=Crop(Port,Season,x,z);
                if(Variety>0 && breed[i]==Variety) Quota++;
            }
            Quota=Quota*4/5;
        }
        public static byte Crop(int port,int season,float x,float z)
        {
            int leg=port%6;
            double a=leg==1 || leg==4 ? Math.Sqrt(x*x+z*z)*.92 : x*.73+z*.24;
            double n=Math.Sin(a+port)+Math.Cos(z*.94-season+leg*x*.11)+.6*Math.Sin(x*1.6-z*.64+port/6);
            return (byte)(n>1.78 ? 2 : n< -1.12 ? 1 : 0);
        }
        public bool Standing(int port,int cell)
        {
            if(port==Port) return field[cell]==Bed.Growing;
            var r=archive[port];
            return r==null || (r.Data[cell/4]&(1<<(cell%4*2)))==0;
        }
        // Only called on a request or after the selected patch is gathered.
        // The scan always returns a real, currently harvestable bed.
        public int FindPatch(bool objective, bool order=false, bool looseOnly=false, bool cropOnly=false)
        {
            if(cropOnly && !NeedsType) return -1;
            int best=-1;
            float score=float.MaxValue;
            bool pins=objective && !cropOnly && Contacts<Pins.Length;
            bool special=cropOnly || objective && !pins && NeedsType;
            void Consider(int i)
            {
                if(order && !Coast.Plot[i] || looseOnly && field[i]!=Bed.Loose) return;
                if(!Planted(i) || field[i]>=Bed.Packed || special && breed[i]!=Variety) return;
                float x=BedX(i)-X,z=BedZ(i)-Z,d=x*x+z*z;
                if(d>=score) return;
                best=i; score=d;
            }
            if(pins) foreach(int pin in Pins) Consider(pin);
            else {
                int col=(int)Math.Floor((X+Half)/Pitch),row=(int)Math.Floor(Z/Pitch);
                // Outside the square no centre can be closer than radius * pitch.
                for(int r=5;r<=640;r*=2)
                {
                    int left=Math.Max(0,col-r), right=Math.Min(Width-1,col+r);
                    int low=Math.Max(0,row-r), high=Math.Min(Depth-1,row+r);
                    for(int y=low;y<=high;y++)
                        for(int x=left;x<=right;x++) Consider(y*Width+x);
                    if(score<=r*r*Pitch*Pitch || left==0 && right==Width-1 && low==0 && high==Depth-1) break;
                }
            }
            return best;
        }
        public bool NeedsType => SpecialtySold+SpecialtyBag<Quota;
        public bool NeedCrop(int i) => Sold+Packed<Goal || (NeedsType && breed[i]==Variety);
        public bool Tough(int i) => Port>0 && breed[i]!=0 && !Special && (level[0]<3+Region*5 || Leg==4 || Leg==5);

        void FollowTrail()
        {
            int n=level[4];
            if(n==0) return;
            float dx=X-RoverX,dz=Z-RoverZ;
            if(WingOffset!=0) {
                float a=Heading*(float)Math.PI/180;
                float sideX=WingOffset*(float)Math.Cos(a),sideZ=-WingOffset*(float)Math.Sin(a);
                if(Coast.Walkable(X+sideX,Z+sideZ)) { dx+=sideX; dz+=sideZ; }
            }
            float dist=(float)Math.Sqrt(dx*dx+dz*dz);
            float trail=WingOffset!=0 ? 1.1f : 2.1f;
            if(dist>trail)
            {
                float factor=Math.Min(1,(dist-trail)*.19f)/dist;
                RoverX+=dx*factor; RoverZ+=dz*factor;
            }
            rover-=Tick;
            if(rover<=0 && active>0)
            {
                float ahead=.44f/Math.Max(.01f,dist);
                float x=RoverX+dx*ahead,z=RoverZ+dz*ahead;
                if(work>=1) work-=Sweep(x,z,RoverRadius,false,Math.Min((int)work,2+n),Handler.Rover);
                Sweep(x,z,RoverRadius+.26f,true,4+n,Handler.Rover);
                rover=.20f-.12f*Rise(n,18);
            }
        }
        // Fixed-size simulation steps cap displacement, strokes and pickups even on a slow frame.
        public void Step(Controls c)
        {
            if(Afloat) return;
            Ticks++;
            work=Math.Min(Reservoir,work+Tick*FieldRate);
            active=c.Trim ? 1.2f : Math.Max(0,active-Tick);
            Heading = float.IsNaN(c.Heading) || float.IsInfinity(c.Heading) ? 0 : c.Heading%360;
            float speed=(c.Run ? 6.45f : 4.25f)*TravelScale;
            // Leave time for a second stroke when the cutting reserve runs low.
            // At the top of the reserve (and off the crop) the governor is idle.
            if(c.Pace && c.Trim) speed*=Math.Min(1,.08f+work/(Reservoir*.67f));
            float d = Math.Max(1,(float)Math.Sqrt(c.X*c.X+c.Z*c.Z));
            if(d<1e6f)
            {
                float nx=X+speed*Tick*c.X/d,nz=Z+speed*Tick*c.Z/d;
                if(Coast.Walkable(nx,nz)) { X=nx; Z=nz; }
                else if(Coast.Walkable(nx,Z)) X=nx;
                else if(Coast.Walkable(X,nz)) Z=nz;
                else if(Coast.Edge(X,Z-Coast.Mid)>-1.1f) SlideAlongCoast(nx-X,nz-Z);
                if(Z<0 && X>1.7f) {
                    Repel(BoardX,BoardZ,.95f);
                    if(Paid(Port)) Repel(BoardX+.91f,BoardZ+1.15f,.76f);
                }
                Repel(PressX,PressZ,1.39f); Repel(0,LampZ,.78f);
                if(Z< -2 && X< -4.5f) {
                    Repel(-6.74f,-3.39f,.83f);
                    Repel(-6.06f,-4.49f,.83f);
                }
                foreach(var pole in Coast.Poles) {
                    if(Math.Abs(X-pole.x)<.38f) Repel(pole.x,pole.z,.38f);
                }
            }
            int helper=Level(Module.Bee);
            if(Transit>0)
            {
                Transit=Math.Max(0,Transit-Tick);
                if(Transit==0) Unload(true);
            }
            if (Bag>0 && (NearPress || PostUp && Distance(PostX,PostZ)<1.65f)) Unload(false);
            if (c.Interact && NearLight && !Lit)
            {
                if(Ready) { Lit=true; signals|=1UL<<Port; CheckFinish(); return; }
                if(HarvestReady) { Notice?.Invoke("Upgrade the required equipment"); return; }
                Notice?.Invoke(Contacts<Pins.Length ? "Recover the missing brass contacts" : SpecialtySold<Quota ? "Deliver the special crop" : $"Press {Goal-Sold:N0} more cuttings");
            }
            if(helper>=2 && Transit==0 && Bag>0 && (Bag>=Capacity || c.Send || SendFinal || AutoDispatch))
            {
                manifest=Bag; bagTokens=0;
                flightCapacity=Capacity;
                Transit=FlightAt(helper);
            }

            Gust=Math.Max(0,Gust-Tick);
            float dx=(float)Math.Sin(Heading*Math.PI/180), dz=(float)Math.Cos(Heading*Math.PI/180);

            stroke=Math.Max(0,stroke-Tick); vacuum=Math.Max(0,vacuum-Tick); bee=Math.Max(0,bee-Tick);
            if(c.Trim && stroke<=0 && work>=1)
            {
                float r=Radius;
                int hits=Sweep(X+dx*DeckCenter,Z+dz*DeckCenter,r,false,(int)work,Handler.Mower,dx,dz);
                work-=hits;
                stroke=hits>0 ? Periods[Math.Min(4,level[0])]*(1-.60f*Rise(Math.Max(0,level[0]-4),14)) : .04f;
                if(hits>0 && Gust<=0)
                {
                    windCharge+=hits/(85f+Math.Min(10,level[0])*36);
                    if(windCharge>=1) { Gust=6+5*Rise(level[5],22); windCharge=0; }
                }
            }
            if((c.Pull || AutoBag && c.Trim) && vacuum<=0 && Loose>0)
            {
                Sweep(X+dx*1.36f,Z+dz*1.36f,WorkingReach,true,IntakeBatch,Handler.Mower,dx,dz);
                vacuum=On(Kit.Turbine) ? .04f : .065f;
            }
            if(helper>0 && Transit==0 && bee<=0 && Loose>0)
            {
                Sweep(X,Z,ScoutReach,true,4*helper+Level(Module.Fan)*2,Handler.Courier);
                bee=.12f;
            }
            FollowTrail();
        }
        void SlideAlongCoast(float dx,float dz)
        {
            // Project the attempted step onto the shore tangent. Re-test it
            // against the walk mask so a tree or a pier still blocks movement.
            var c=Coast;
            float z=Z-c.Mid;
            float a=c.Edge(X+.09f,z)-c.Edge(X-.09f,z);
            float b=c.Edge(X,z+.09f)-c.Edge(X,z-.09f);
            float len=(float)Math.Sqrt(a*a+b*b);
            if(len<.001f) return;
            a/=len; b/=len;
            float tangent=dx*b-dz*a;
            if(Math.Abs(tangent)<.01f) return;
            float inset=Math.Abs(tangent)*.14f;
            float x2=X+tangent*b-inset*a, z2=Z-tangent*a-inset*b;
            if(c.Walkable(x2,z2)) { X=x2; Z=z2; }
        }
        void Repel(float x,float z,float radius)
        {
            float d=Distance(x,z);
            if(d>=radius || d<.0001f) return;
            X=x+(X-x)*radius/d; Z=z+(Z-z)*radius/d;
        }
        // Keep a center-first contact order when the drive runs short of power.
        // The working edge is a rectangle in deck space, regardless of camera tilt.
        // The antenna can extend Bumble's radius to 9.52 m. Keep the
        // original tie order at short range and include the entire outer ring.
        readonly struct Offset
        {
            public readonly int X,Z,Squared;
            public Offset(int x,int z) { X=x; Z=z; Squared=x*x+z*z; }
        }
        static readonly Offset[] ordered=Offsets();
        static Offset[] Offsets()
        {
            var near=new Offset[35*35];
            for(int i=0;i<near.Length;i++) near[i]=new Offset(i%35-17,i/35-17);
            Array.Sort(near,(a,b)=>a.Squared.CompareTo(b.Squared));
            int reach=(int)Math.Ceiling(9.52f/Pitch)+1;
            var outer=new System.Collections.Generic.List<Offset>();
            for(int z=-reach;z<=reach;z++)
            for(int x=-reach;x<=reach;x++)
                if(Math.Abs(x)>17 || Math.Abs(z)>17) outer.Add(new Offset(x,z));
            outer.Sort((a,b)=>a.Squared.CompareTo(b.Squared));
            var result=new Offset[near.Length+outer.Count];
            int l=0,r=0;
            for(int i=0;i<result.Length;i++)
                result[i]=r==outer.Count || l<near.Length && near[l].Squared<=outer[r].Squared ? near[l++] : outer[r++];
            return result;
        }
        int Sweep(float x,float z,float radius,bool pull,int limit,Handler handler,float dx=0,float dz=0)
        {
            if(pull && (Loose==0 || Bag==Capacity)) return 0;
            int w=Width,h=Depth;
            float half=w*Pitch*.5f;
            int mx=(int)Math.Floor((x+half)/Pitch), mz=(int)Math.Floor(z/Pitch);
            float range=radius/Pitch+1.55f;
            float maxSquared=range*range;
            int hits=0;
            var soil=Coast.Soil;
            var target=pull ? Bed.Loose : Bed.Growing;
            foreach(var delta in ordered)
            {
                if(delta.Squared>maxSquared) break;
                int col=mx+delta.X,row=mz+delta.Z;
                if((uint)row>=h || (uint)col>=w) continue;
                int i=row*w+col;
                if(field[i]!=target || !soil[i]) continue;
                float a=(col+.5f)*Pitch-half-x,b=(row+.5f)*Pitch-z;
                if(handler==Handler.Mower && !pull)
                {
                    if(Math.Abs(a*dz-b*dx)>radius || Math.Abs(a*dx+b*dz)>DeckDepth) continue;
                }
                else if(a*a+b*b>radius*radius || handler==Handler.Mower && a*dx+b*dz< -1.27f) continue;
                if(pull)
                {
                    if(Bag==Capacity) return hits;
                    Pack(i);
                }
                else
                {
                    if(Tough(i) && !split[i])
                    {
                        split[i]=true;
                        Changed?.Invoke(i,Bed.Growing,handler);
                        if(++hits==limit) return hits;
                        continue;
                    }
                    split[i]=false;
                    Loose++; field[i]=Bed.Loose;
                    // One bit of lay survives bagging and pressing. Opposite
                    // headings on adjacent passes give opposite reflectance.
                    if((Heading+360+45)%360>=180) nap[i/8]|=(byte)(1<<(i%8));
                }
                Changed?.Invoke(i,field[i],handler);
                // The fitted chute captures the fresh cut before the suction
                // brush looks for old clippings, even on a one-tick tap.
                if(!pull && handler==Handler.Mower && AutoBag && Bag<Capacity) {
                    Pack(i);
                    Changed?.Invoke(i,Bed.Packed,handler);
                }
                if(++hits==limit) return hits;
            }
            return hits;
        }
        void Pack(int i)
        {
            cargo[Packed++]=i; PackedValue+=Value(i); bagTokens+=Value(i);
            Loose--; field[i]=Bed.Packed;
            if(Variety>0 && breed[i]==Variety) SpecialtyBag++;
            if(Coast.Plot[i]) OrderPacked++;
            Recover(i);
            if(Array.IndexOf(Pins,i)<0) return;
            Contacts++;
            Notice?.Invoke($"Brass contact recovered   {Contacts} / {Pins.Length}");
        }
        void Unload(bool flight)
        {
            // Packed cargo is a queue. Bumble owns the prefix until landing.
            int quantity=flight ? manifest : Bag;
            if(quantity==0) return;
            bool wasReady=Ready, open=OrderSold<Target(Port);
            int payout=flight ? FlightWorth : BagWorth;
            int start=flight ? 0 : manifest;
            int value=0;
            for(int i=0;i<quantity;i++)
            {
                int id=cargo[start+i];
                value+=Value(id); field[id]=Bed.Delivered;
                if(Coast.Plot[id]) { OrderPacked--; OrderSold++; }
                if(Variety>0 && breed[id]==Variety) { SpecialtySold++; SpecialtyBag--; }
            }
            if(flight) Array.Copy(cargo,quantity,cargo,0,Packed-quantity);
            Packed-=quantity; PackedValue-=value;
            bool full=quantity==(flight ? flightCapacity : Capacity);
            if(!flight) bagTokens=0;
            Cash+=payout; Sold+=quantity; LifetimeSold+=quantity; Turnovers++;
            Delivered?.Invoke(flight);
            Notice?.Invoke((flight ? "Bumble delivered" : "Pressed")+$"   {quantity}    +{payout} tokens"+(full?"   (+20%)":""));
            if(flight) { Transit=0; manifest=flightCapacity=0; }
            if(open && CanClaim(Port)) Notice?.Invoke($"Order filled    ·    Claim {Fee(Port):N0} tokens in Orders");
            if(!wasReady && Ready) Notice?.Invoke("Power restored!   Light the relay");
            if(Sold==Count && !CleanSweep(Port)) {
                clean|=1UL<<Port;
                int reward=Array.IndexOf(SweepGoals,Sweeps);
                Notice?.Invoke(reward>0 ? "Clean sweep!    "+Finishes[reward]+" paint unlocked" : "Clean sweep!    Every cutting delivered");
            }
        }
    }
}
