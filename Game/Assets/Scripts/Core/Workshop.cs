using System;

namespace Windwick
{
    public sealed partial class Voyage
    {
        public const int Tracks=6;
        readonly int[] level=new int[Tracks];
        public static readonly string[] Modules={"Mower","Catcher","Pickup","Bumble","Rover","Dynamo"};
        static readonly string[][] Items={
            new[]{"Sickle bar","Spiral reel","Twin reel","Twin rotary","Triple rotary"},
            new[]{"Cloth bin","Mesh bin","Vented bin","Grass hopper","Max hopper"},
            new[]{"Brush vacuum","Power brush","Twin fan","Cyclone","Turbo cyclone"},
            new[]{"Offline","Bee scout","Bee courier","Express bee","Queen bee"},
            new[]{"Offline","Trail rover","Row finder","Field scout","Meadow pilot"},
            new[]{"Hand crank","Copper coil","Field post","Twin cell","Flux drive"}};
        static readonly int[][] Costs={
            new[]{80,620,1820,2990},new[]{60,350,1150,2150},
            new[]{70,430,1380,2370},new[]{270,1450,2280,2930},
            new[]{1400,2050,2460,3060},new[]{430,840,1550,2580}};
        static readonly int[] Caps={90,180,360,630,1050};
        static readonly float[] Radii={.56f,.71f,1.04f,1.30f,1.60f};
        static readonly float[] Periods={.08f,.06f,.05f,.04f,.035f};
        public int Level(Module m) => level[(int)m];
        public int GoalModule { get; private set; }=-1;
        public void TrackModule(Module m) {
            if((uint)m>=Tracks) return;
            GoalKit=-1;
            GoalModule=GoalModule==(int)m ? -1 : (int)m;
        }
        public int Ranks => level[0]+level[1]+level[2]+level[3]+level[4]+level[5];
        public string Item(Module m,int offset=0)
        {
            int n=Level(m)+offset;
            return Items[(int)m][Math.Min(4,n)]+(n<=4?"":" "+(n-3));
        }
        public int Price(Module m) => PriceAt((int)m,Level(m));
        static int PriceAt(int m,int n)
        {
            return n<4 ? Costs[m][n] : (int)Math.Min(100000000,(long)(n+4)*(n+4)*(49+m));
        }
        // Quote the entire gap to this island's requirements, including every
        // intermediate rank. Spending is still an explicit workshop action.
        public int RefitCost => CostAt(Port);
        public bool Refit()
        {
            if(Equipped || Cash<RefitCost) return false;
            for(int i=0;i<Tracks;i++) while(level[i]<Required((Module)i)) Buy((Module)i);
            return true;
        }
        public bool Buy(Module m)
        {
            if((uint)m>=Tracks || Cash<Price(m)) return false;
            Cash-=Price(m); level[(int)m]++;
            if(GoalModule==(int)m) GoalModule=-1;
            UpdateMotor();
            return true;
        }
        static float Rise(int n,float half) => n/(n+half);
        static float WidthAt(int n) => n<=4 ? Radii[n] : 1.60f+.66f*Rise(n-4,25);
        static int BagAt(int n) => n<=4 ? Caps[n] : 1050+80*(n-4);
        static float PullAt(int n) => 1.12f+.24f*Math.Min(4,n)+1.39f*Rise(Math.Max(0,n-4),23);
        float FlightAt(int n) => (n<3 ? TransitMax : n==3 ? 2.25f : 1.65f*(1-Rise(n-4,14))+.24f)*(On(Kit.Express) ? .6f : 1);
        // Optional equipment. Lighting beacons unlocks the offer, never the purchase.
        public int Bagger {get; private set;}
        public bool AutoBag {get; private set;}
        public const int LinkCost=950, CompactorCost=3600;
        public const int LinkLights=3, CompactorLights=9;
        public int BaggerPrice => Bagger==0 ? LinkCost : CompactorCost;
        public int BaggerGate => Bagger==0 ? LinkLights : CompactorLights;
        public bool BaggerAvailable => Bagger<2 && (Season>0 || Lights>=BaggerGate);
        public bool FitBagger()
        {
            if(!BaggerAvailable || Cash<BaggerPrice) return false;
            Cash-=BaggerPrice;
            Bagger++;
            if(Bagger==1) AutoBag=true;
            return true;
        }
        public void ToggleBagger() { if(Bagger>0) AutoBag=!AutoBag; }
        int LoadAt(int n) => BagAt(n)*(Bagger>=2 ? 3 : 2)/2;
        public int Capacity => LoadAt(level[1]);
        public float Radius => WidthAt(level[0])*(Special && !On(Kit.Extension) ? .90f : 1);
        public int Decks => level[0]<2 ? 1 : level[0]<4 ? 2 : 3;
        public float PullRadius => PullAt(level[2]);
        public float RoverRadius => .56f+.47f*Rise(level[4],14);
        public float FieldRate {get; private set;}
        public bool Special {get; private set;}
        public int Required(Module m)
        {
            // Gates are checked at the relay, never on entry to a meadow.
            return RankAt(m,Port);
        }
        static int RankAt(Module m,int Port)
        {
            int i=(int)m;
            if(Port==0) return i==0 ? 1 : 0;
            if(i==0) return 1+(Port+1)/2;
            if(i==1) return 1+Port*2/5;
            if(i==2) return (Port+1)/3;
            if(i==3) return (Port+1)/3;
            return Math.Max(0,(Port-(i==4 ? 3 : 2))/3);
        }
        public int Shortfall
        {
            get
            {
                for(int i=0;i<Tracks;i++) if(level[i]<Required((Module)i)) return i;
                return -1;
            }
        }
        public bool Equipped => Shortfall<0;
        // Reallocate earned tokens without ever increasing their total.
        public bool CanRefund(Module m)
        {
            if((uint)m>=Tracks || level[(int)m]<=Required(m)) return false;
            for(int i=0;i<Stages;i++) if(Powered(i) && level[(int)m]<=RankAt(m,i)) return false;
            if(m==Module.Satchel && Bag>LoadAt(level[1]-1)) return false;
            if(m==Module.Bee && Transit>0) return false;
            return true;
        }
        public bool Refund(Module m)
        {
            if(!CanRefund(m)) return false;
            level[(int)m]--;
            if(level[5]<2) PostUp=false;
            Cash+=Price(m);
            UpdateMotor();
            return true;
        }
        public Module Suggested
        {
            get
            {
                if(Shortfall>=0) return (Module)Shortfall;
                // Beginners get a useful first cut, a larger bag and a pickup helper.
                if(level[0]==0) return Module.Head;
                if(level[1]==0) return Module.Satchel;
                if(level[3]==0) return Module.Bee;
                if(level[2]==0) return Module.Fan;
                if(level[0]<2) return Module.Head;
                if(level[1]<2) return Module.Satchel;
                if(level[3]<2) return Module.Bee;
                int least=0;
                for(int i=1;i<Tracks;i++)
                    if(Price((Module)i)*Weight[i]<Price((Module)least)*Weight[least]) least=i;
                return (Module)least;
            }
        }
        static readonly float[] Weight={.62f,1,1.27f,1.12f,.92f,.85f};
        public string NextEffect(Module m)
        {
            int n=Level(m)+1;
            switch(m)
            {
                case Module.Head: return $"{WidthAt(n)*2:0.00} m span, faster cuts";
                case Module.Satchel: return $"{LoadAt(n):N0} cuttings per load";
                case Module.Fan: return $"{PullAt(n):0.00} m reach, stronger pull";
                case Module.Bee: return n==1 ? "Gathers loose grass" : n==2 ? "Delivers full bags" : $"{FlightAt(n):0.00}s trips, wider pickup";
                case Module.Rover: return n==1 ? "Cuts along your trail" : $"{.56f+.47f*Rise(n,14):0.00} m auto trim radius";
                default: return n==2 ? "Field press, faster boat" : $"{6+5*Rise(n,22):0.0}s gust, {(17+13*Rise(n,12))*3.6:0.0} km/h boat";
            }
        }
        void UpdateMotor()
        {
            float strength=level[0]+.26f*level[5]+.19f*level[4];
            FieldRate=Route.Throughput(Port)*(.32f+.68f*Rise((int)(strength*10),19+Region*6));
        }
        public void ChangeTool() { if(Port>0) Special=!Special; }
    }
}
