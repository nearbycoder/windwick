using System;

namespace Windwick
{
    // The test pilot has perfect knowledge of the field, but no privileged
    // actions. Purchases use Buy(), just like clicking a workshop button.
    public sealed class Pilot
    {
        int target=-1, refresh, watch, retreat, previousPort=-1;
        float lastX,lastZ;
        public int Purchases;
        public bool FinishField;
        public void Equip(Voyage g)
        {
            if(g.Equipped && g.Cash>=g.BaggerPrice && g.FitBagger()) Purchases++;
            while(g.Buy(g.Suggested)) Purchases++;
            if(g.Port>0 && !g.Special) g.ChangeTool();
        }
        int Find(Voyage g)
        {
            if(FinishField) return g.FindPatch(false);
            if(g.Sold+g.Packed>=g.Goal)
                foreach(int pin in g.Pins) if(g.State(pin)<Bed.Packed) return pin;
            int x=(int)((g.X+g.Half)/Voyage.Pitch),z=(int)(g.Z/Voyage.Pitch);
            int nearest=-1;
            float best=float.MaxValue;
            for(int radius=5;radius<400;radius*=2)
            {
                for(int row=Math.Max(0,z-radius);row<=Math.Min(z+radius,g.Depth-1);row++)
                for(int col=Math.Max(0,x-radius);col<=Math.Min(x+radius,g.Width-1);col++)
                {
                    int i=row*g.Width+col;
                    if(!g.Planted(i) || g.State(i)>=Bed.Packed || !g.NeedCrop(i)) continue;
                    float dx=g.BedX(i)-g.X,dz=g.BedZ(i)-g.Z;
                    float d=dx*dx+dz*dz;
                    if(g.State(i)==Bed.Loose) d*=.5f;
                    if(d>=best) continue;
                    best=d; nearest=i;
                }
                if(nearest>=0) break;
            }
            return nearest;
        }
        public Controls Drive(Voyage g)
        {
            bool ready=g.Ready && (!FinishField || g.Sold==g.Count);
            bool full=g.Bag==g.Capacity;
            bool send=g.Bag>0 && (full || (g.Sold<g.Goal && g.Sold+g.Packed>=g.Goal) ||
                (g.SpecialtySold<g.Quota && !g.NeedsType));
            float tx, tz; bool mow=false;
            if(FinishField) send=g.Bag>0 && (full || g.Sold+g.Packed==g.Count);
            if(ready) { tx=0; tz=g.LampZ; }
            else if(send && g.Level(Module.Bee)<2)
            {
                tx=Voyage.PressX; tz=Voyage.PressZ; target=-1;
            }
            else
            {
                if(target<0 || target>=g.Cells || g.State(target)>=Bed.Packed || refresh--<=0)
                {
                    target=Find(g); refresh=45;
                }
                if(target<0) return new Controls{Send=send};
                tx=g.BedX(target); tz=g.BedZ(target); mow=true;
            }
            float x=tx-g.X,z=tz-g.Z;
            float dist=g.Distance(tx,tz);
            if(g.NearPress && g.Z<Voyage.PressZ+.1f && tz>=0) x=3;
            if(g.NearLight && !ready && g.Z>g.LampZ && tz<g.Length) x=4;
            if(previousPort!=g.Port) { previousPort=g.Port; retreat=watch=0; }
            if(watch--<=0) {
                if(mow && dist>3 && g.Distance(lastX,lastZ)<.55f) retreat=49;
                lastX=g.X; lastZ=g.Z; watch=74;
            }
            if(retreat>0 && mow) {
                retreat--; x=-g.X; z=g.Length*.5f-g.Z; dist=999; target=-1;
            }
            float heading=(float)(Math.Atan2(x,z)*180/Math.PI);
            // A target underneath the handle requires backing up to align the deck.
            if(mow && dist<1.4f)
            {
                if(dist<.005f) { x=0; z=-1; }
                else { x=-x/dist; z=-z/dist; }
            }
            return new Controls {X=x,Z=z,Heading=heading,
                Run=true,Trim=!ready && !full,
                Pull=!g.AutoBag || full || ready,Send=send,Interact=ready && g.NearLight};
        }
    }
}

namespace Windwick
{
    // Use the same charted fairway as the player, then approach
    // the selected pier from open water. Uses the same helm as a human.
    public sealed class Navigator
    {
        int leg;
        readonly Fairway path;
        public Fairway Course => path;
        public int CurrentLeg => leg;
        public Navigator(Voyage g,int port)
        {
            if(!g.Afloat) throw new InvalidOperationException("Board first");
            g.MarkPort(port);
            path=new Fairway(g.BoatX,g.BoatZ,port);
        }
        public bool Drive(Voyage g)
        {
            if(g.Dock==g.Destination) return g.Disembark();
            Steer(g);
            return false;
        }
        // Course assist never docks, teleports, or advances harvesting.
        public bool Steer(Voyage g)
        {
            if(!g.Afloat || path.Port!=g.Destination) return true;
            if(g.Dock==path.Port) {
                g.Helm(0,0,false,true);
                return g.Speed==0;
            }
            float dx=path.X[leg]-g.BoatX,dz=path.Z[leg]-g.BoatZ;
            double d=Math.Sqrt(dx*dx+dz*dz);
            if(d<2 && leg+1<path.Count) {leg++; g.Helm(0,0,true,true); return false;}
            double error=(Math.Atan2(dx,dz)*180/Math.PI-g.Course+540)%360-180;
            float speed=Math.Abs(error)>18 ? 0 : Math.Min(1,(float)Math.Sqrt(d*22)/g.TopSpeed);
            g.Helm((float)Math.Max(-1,Math.Min(1,error/3)),speed,true);
            return false;
        }
    }
}

namespace Windwick
{
    public sealed class Crossing
    {
        readonly int target;
        Navigator nav;
        public Crossing(int port) { target=port; }
        public bool Drive(Voyage g)
        {
            if(nav!=null) return nav.Drive(g);
            if(g.Board()) { nav=new Navigator(g,target); return false; }
            float x=-g.X,z=-10-g.Z;
            if(g.Z>g.LampZ-.85f && Math.Abs(g.X)<1.1f) { x=2; z=-1; }
            if(g.NearPress && g.Z>-4.5f) x=8;
            g.Step(new Controls{X=x,Z=z,Run=true,Heading=180});
            return false;
        }
    }
}
