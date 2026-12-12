using System;

namespace Windwick
{
    // A marked bed is still an ordinary bed. Only delivery at the press counts
    // toward a contract. Rebuild the tally from the field on load and docking.
    public sealed partial class Voyage
    {
        public static readonly string[] Clients={
            "Mara's mill","Glasshouse crew","Bell keepers","Channel survey","Cable yard",
            "Mountain railway","Water board","Foundry crew","Ferry office"};
        public static readonly string[] OrderNames={
            "Landing circle","Twin nurseries","Inspection lane","Crossing paths","Orchard ring","Three terraces"};
        public static readonly string[] Briefs={
            "Clear a round landing site for the supply crew.",
            "The growers need both beds cut before they transplant.",
            "Cut a diagonal path for the team tracing the cable.",
            "Open both paths so the repair carts can cross the meadow.",
            "Clear a ring around the orchard site for a new fence.",
            "Cut three long rows for the next delivery of seedlings."};
        ulong paid;
        int pennants;
        public bool Pennant(int district) => (pennants & (1<<district))!=0;
        public int DistrictPaid(int district)
        {
            int n=0;
            for(int j=0;j<6;j++) if(Paid(district*6+j)) n++;
            return n;
        }
        public int Orders {
            get { int n=0; for(ulong bits=paid;bits!=0;bits&=bits-1) n++; return n; }
        }
        public bool Paid(int p) => (paid & (1UL<<p))!=0;
        public int OrderSold {get; private set;}
        public int OrderPacked {get; private set;}
        public int OrderAt(int p) => p==Port ? OrderSold : archive[p]?.Order ?? 0;
        public static int Target(int p) => (Coastline.At(p).Plots*9+9)/10;
        public static int Fee(int p) => Target(p)*(1+p/Route.Legs);
        public bool CanClaim(int p) => (uint)p<Stages && !Paid(p) && OrderAt(p)>=Target(p);
        public bool Claim(int p)
        {
            if(!CanClaim(p)) return false;
            paid|=1UL<<p;
            Cash+=Fee(p);
            if(DistrictPaid(p/6)==6) pennants|=1<<(p/6);
            return true;
        }
        public int Unclaimed {
            get {
                int amount=0;
                for(int i=0;i<Stages;i++) if(CanClaim(i)) amount+=Fee(i);
                return amount;
            }
        }
        public int ClaimAll()
        {
            int before=Cash;
            for(int i=0;i<Stages;i++) Claim(i);
            return Cash-before;
        }
        public static bool InPlot(int port,float x,float z)
        {
            if(port/Route.Legs%2==1) x=-x;
            float r=x*x+z*z;
            switch(port%Route.Legs) {
                case 0: return x*x+(z+.23f)*(z+.23f)<.135f;
                case 1: return (Math.Abs(x)-.395f)*(Math.Abs(x)-.395f)+z*z<.0625f;
                case 2: return Math.Abs(x+.52f*z)<.123f && Math.Abs(z)<.77f;
                case 3: return (Math.Abs(x)<.095f || Math.Abs(z)<.09f) && r<.53f;
                case 4: return r>.16f && r<.31f;
                default: return Math.Abs(x)<.55f && (Math.Abs(z)<.075f || Math.Abs(Math.Abs(z)-.36f)<.07f);
            }
        }
        public int OrderLeft => Math.Max(0,Target(Port)-OrderSold-OrderPacked);
        public int CostAt(int port)
        {
            int total=0;
            for(int i=0;i<Tracks;i++)
                for(int n=level[i];n<RankAt((Module)i,port);n++) total+=PriceAt(i,n);
            return total;
        }
        public int MissingRanks(int port)
        {
            int ranks=0;
            for(int i=0;i<Tracks;i++) ranks+=Math.Max(0,RankAt((Module)i,port)-level[i]);
            return ranks;
        }
        public int RegionLights(int region)
        {
            int n=0;
            for(int i=0;i<Route.Legs;i++) if(Powered(region*Route.Legs+i)) n++;
            return n;
        }

        // Each kit is independent. The owner can switch it off without removing it.
        public enum Kit { Skirts, Dispatch, Wing, Propeller, Range, Express, Turbine, Extension }
        public static readonly string[] KitNames={"Pickup skirts","Dispatch switch","Offset hitch","High-thrust prop",
            "Scout antenna","Express motor","Twin impeller","Sliding deck"};
        public static readonly int[] KitGates={6,12,18,24,30,36,42,48},
            KitCosts={2850,6250,12800,19500,26000,33000,39000,48000};
        int kits, enabled;
        public int GoalKit {get; private set;}=-1;
        public void TrackKit(Kit k) {
            if((uint)k>=KitGates.Length || Fitted(k)) return;
            GoalModule=-1;
            GoalKit=GoalKit==(int)k ? -1 : (int)k;
        }
        public int SavingsTarget => GoalKit>=0 ? KitCosts[GoalKit] :
            GoalModule>=0 ? Price((Module)GoalModule) : 0;
        public string SavingsName => GoalKit>=0 ? KitNames[GoalKit] :
            GoalModule>=0 ? Modules[GoalModule] : "";
        public int ReadyKit {
            get {
                for(int i=0;i<KitNames.Length;i++)
                    if(!Fitted((Kit)i) && Available((Kit)i) && Cash>=KitCosts[i]) return i;
                return -1;
            }
        }
        public bool Fitted(Kit k) => (kits & (1<<(int)k))!=0;
        public bool On(Kit k) => (enabled & (1<<(int)k))!=0;
        public bool Available(Kit k) => (uint)k<KitGates.Length && (Season>0 || Lights>=KitGates[(int)k]);
        public bool Fit(Kit k)
        {
            if(!Available(k) || Fitted(k) || Cash<KitCosts[(int)k]) return false;
            if(GoalKit==(int)k) GoalKit=-1;
            Cash-=KitCosts[(int)k]; kits|=1<<(int)k; enabled|=1<<(int)k;
            return true;
        }
        public bool Switch(Kit k)
        {
            if((uint)k>=KitGates.Length || !Fitted(k)) return false;
            enabled^=1<<(int)k;
            return true;
        }
        public bool SendFinal => On(Kit.Dispatch) && Bag>0 &&
            (Sold+Packed==Count || (!Lit && Contacts==Pins.Length && Sold+Packed>=Goal && !NeedsType &&
            (Sold<Goal || SpecialtySold<Quota)) || !Paid(Port) && OrderSold<Target(Port) && OrderLeft==0);
        public float WorkingReach => Math.Max(PullRadius,Radius+.24f)+(On(Kit.Skirts) ? .85f : 0);
        public float ScoutReach => 1.65f+3.8f*Rise(level[3],6)+1.67f*Rise(level[2],8)+(On(Kit.Range) ? 2.4f : 0);
        public int IntakeBatch => (6+level[2]*6)*(On(Kit.Turbine) ? 2 : 1);
        public bool WingLeft {get; private set;}
        public float WingOffset => On(Kit.Wing) ? (WingLeft ? -1 : 1)*(Radius+RoverRadius*.54f) : 0;
        public void ReverseHitch() { if(Fitted(Kit.Wing)) WingLeft=!WingLeft; }
        public int DispatchAt {get; private set;}=100;
        public bool AutoDispatch => On(Kit.Dispatch) && DispatchAt<100 && Bag*100>=DispatchAt*Capacity;
        public void CycleDispatch() {
            if(Fitted(Kit.Dispatch)) DispatchAt=DispatchAt==100 ? 50 : DispatchAt==50 ? 75 : DispatchAt==75 ? 90 : 100;
        }
    }
}
