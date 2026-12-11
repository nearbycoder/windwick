using System;

namespace Windwick
{
    public sealed partial class Voyage
    {
        public const int Tracks=6;
        readonly int[] level=new int[Tracks];
        public static readonly string[] Modules={"Cutter","Satchel","Suction","Bumble","Rover","Dynamo"};
        static readonly string[][] Items={
            new[]{"Pocket comb","Tide reel","Twin reel","Sunwheel","Solar crown"},
            new[]{"Canvas bag","Waxed pack","Bellows pack","Cargo pod","Freight pod"},
            new[]{"Hand fan","Sea breeze","Gale intake","Whirlwind","Cyclone"},
            new[]{"Offline","Bee scout","Bee courier","Express bee","Queen bee"},
            new[]{"Offline","Trail rover","Row finder","Field scout","Meadow pilot"},
            new[]{"Hand crank","Copper coil","Field post","Twin cell","Flux drive"}};
        static readonly int[][] Costs={
            new[]{80,620,1820,2990},new[]{60,350,1150,2150},
            new[]{70,430,1380,2370},new[]{270,1450,2280,2930},
            new[]{1400,2050,2460,3060},new[]{430,840,1550,2580}};
        static readonly int[] Caps={90,180,360,630,1050};
        static readonly float[] Radii={.58f,.84f,1.06f,1.36f,1.72f};
        static readonly float[] Periods={.25f,.20f,.16f,.14f,.105f};
        public int Level(Module m) => level[(int)m];
        public int Ranks => level[0]+level[1]+level[2]+level[3]+level[4]+level[5];
        public string Item(Module m,int offset=0)
        {
            int n=Level(m)+offset;
            return Items[(int)m][Math.Min(4,n)]+(n<=4?"":" "+(n-3));
        }
        public int Price(Module m)
        {
            int n=Level(m);
            return n<4 ? Costs[(int)m][n] : (int)Math.Min(100000000,(long)(n+4)*(n+4)*(49+(int)m));
        }
        public bool Buy(Module m)
        {
            if((uint)m>=Tracks || Cash<Price(m)) return false;
            Cash-=Price(m); level[(int)m]++;
            UpdateMotor();
            return true;
        }
        static float Rise(int n,float half) => n/(n+half);
        static float WidthAt(int n) => n<=4 ? Radii[n] : 1.72f+1.88f*Rise(n-4,25);
        static int BagAt(int n) => n<=4 ? Caps[n] : 1050+80*(n-4);
        static float PullAt(int n) => 1.42f+.53f*Math.Min(4,n)+3.3f*Rise(Math.Max(0,n-4),23);
        static float FlightAt(int n) => n<3 ? TransitMax : n==3 ? 2.25f : 1.65f*(1-Rise(n-4,14))+.24f;
        public int Capacity => BagAt(level[1]);
        public float Radius => WidthAt(level[0])*(Gust>0 ? 1.28f : 1)*(Special ? .78f : 1);
        public float PullRadius => PullAt(level[2]);
        public float RoverRadius => .82f+1.58f*Rise(level[4],14);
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
            if(m==Module.Satchel && Bag>BagAt(level[1]-1)) return false;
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
                case Module.Satchel: return $"{BagAt(n):N0} cuttings per load";
                case Module.Fan: return $"{PullAt(n):0.00} m reach, stronger pull";
                case Module.Bee: return n==1 ? "Gathers loose grass" : n==2 ? "Delivers full bags" : $"{FlightAt(n):0.00}s trips, wider pickup";
                case Module.Rover: return n==1 ? "Cuts along your trail" : $"{.82f+1.58f*Rise(n,14):0.00} m auto trim radius";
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
