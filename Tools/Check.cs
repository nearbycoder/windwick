using System;
using Windwick;

static class Check
{
    static void Assert(bool ok,string message) { if(!ok) throw new Exception(message); }
    static void Audit(Voyage g)
    {
        int[] beds=new int[4];
        int value=0;
        for(int i=0;i<g.Cells;i++) {
            beds[(int)g.State(i)]++;
            if(g.State(i)==Bed.Packed) value+=g.Value(i);
        }
        Assert(value==g.BagValue && beds[1]==g.Loose && beds[2]==g.Bag && beds[3]==g.Sold,"Conservation");
        Assert(g.Cash>=0 && g.Bag<=g.Capacity,"Economy");
        Assert(!g.Lit || g.Ready,"Beacon shortcut");
        var data=g.Save();
        var copy=Voyage.Load(data);
        Assert(copy!=null && copy.Save()==data,"Restore round trip");
        Assert(Voyage.Load(data.Substring(1))==null,"Tampered save");
    }
    static void Cross(ref Voyage g, int destination, bool reload=false)
    {
        var trip=new Crossing(destination);
        for(int t=0;t<18000;t++)
        {
            if(trip.Drive(g)) {
                Assert(g.Port==destination && !g.Afloat,"Wrong dock");
                Audit(g); return;
            }
            if(reload && t%643==0) g=Voyage.Load(g.Save())??throw new Exception("Save at sea");
        }
        throw new Exception($"Stranded from {g.Port} to {destination}: {g.Afloat} {g.X},{g.Z} Boat {g.BoatX},{g.BoatZ} course {g.Course}");
    }
    static void GateTests()
    {
        var g=new Voyage();
        var pilot=new Pilot();
        // Earn a complete first contract without opening the workshop.
        for(int i=0;i<80000 && !g.HarvestReady;i++) g.Step(pilot.Drive(g));
        Assert(g.HarvestReady && g.Ranks==0 && !g.Ready,"No free equipment");
        for(int i=0;i<1800;i++) g.Step(new Controls {X=-g.X,Z=g.LampZ-g.Z,Interact=true});
        Assert(g.NearLight && !g.Lit && !g.NewSeason(),"Equipment bypass");
        int cash=g.Cash;
        for(int i=0;i<80;i++) {
            Assert(g.Buy(Module.Satchel) && g.Refund(Module.Satchel),"Reallocation");
            Assert(g.Cash==cash,"Refund profit");
        }
        Assert(g.Buy(Module.Head) && !g.Refund(Module.Head),"Required cutter");
        g.Step(new Controls {Interact=true});
        Assert(g.Lit && !g.Won && !g.NewSeason(),"Double sail");
        int delivered=g.Sold+g.Bag;
        Cross(ref g,53,true);
        Assert(!g.Lit && !g.Won && !g.Ready && g.Sold==0 && g.Lights==1,"Last island shortcut");
        for(int i=0;i<880;i++) g.Step(pilot.Drive(g));
        Cross(ref g,0,true);
        Assert(g.Lit && g.Sold==delivered && !g.Won,"Beacon persistence");
        int other=g.LifetimeSold-g.Sold,credit=g.Cash;
        Cross(ref g,53);
        Assert(other>0 && g.Sold==other && g.Cash==credit && g.Ranks==1 && !g.Won,"Duplicate credit on return");
        Console.WriteLine("Open sea, unfinished revisit, save at sea, shortcut and refund checks passed.");

        double floor=0;

        int beds=0;
        for(int j=0;j<Route.Stops;j++) {

            beds+=Route.Goal(j);
            floor+=(Route.Goal(j)-Voyage.Reservoir)/Route.Throughput(j);
        }
        Assert(floor>7200,"Throughput bound");
        Console.WriteLine($"Minimum {beds:N0} unique deliveries, theoretical lower bound {TimeSpan.FromSeconds(floor)}");
    }
    static void Main()
    {
        var empty=new Voyage();
        Assert(!empty.NewSeason() && !empty.Buy(Module.Head) && !empty.Buy((Module)77),"Early actions");
        for(int i=0;i<10000;i++) empty.Step(new Controls {Z=1,Interact=true,Pull=true,Run=true,Send=true});
        Assert(!empty.Lit && empty.Cash==0 && empty.Cut==0,"Vacuum only");
        for(int i=0;i<10000;i++) empty.Step(new Controls {Trim=true,Heading=180,Z=-1,Interact=true});
        Assert(empty.Loose>0 && empty.Cash==0 && empty.Sold==0,"Trim only");
        for(int i=0;i<1000;i++) empty.Step(new Controls {X=-1,Z=0,Run=true,Interact=true});
        Assert(!empty.Lit && empty.Cash==0,"Empty sales");
        Audit(empty);
        GateTests();
        for(int run=0;run<3;run++)
        {
            Voyage g=new Voyage();
            var pilot=new Pilot();
            int purchases=0;
            for(int stage=0;stage<Route.Stops;stage++)
            {
                float start=g.Time;
                int trips=g.Turnovers;
                for(int t=0;t<200000 && !g.Lit;t++)
                {
                    if(run<2) pilot.Equip(g);
                    else
                    {
                        // Aggressive strategy: buy only required parts, then
                        // concentrate spare tokens in cutter speed and logistics.
                        if(g.Port>0 && !g.Special) g.ChangeTool();
                        while(g.Shortfall>=0 && g.Buy((Module)g.Shortfall)) {}
                        if(g.Equipped && g.Level(Module.Bee)<2) g.Buy(Module.Bee);
                        else if(g.Equipped)
                        {
                            if(g.Level(Module.Satchel)<g.Level(Module.Head)/2) g.Buy(Module.Satchel);
                            else g.Buy(Module.Head);
                        }
                    }

                    var c=pilot.Drive(g);
                    if(run==1) c.Run=false;

                    if(run==0 && purchases==0 && g.Level(Module.Head)>0)
                    {Console.WriteLine($"First upgrade at {g.Time:F1}s");purchases++;}
                    int sold=g.Sold;
                    g.Step(c);
                    Assert(g.Sold>=sold && !(!g.Lit && g.NewSeason()),"Replay");
                    if(t%4559==0) {Audit(g); if(run==1)g=Voyage.Load(g.Save());}
                }
                Audit(g);
                Assert(g.Time-start+.1f>=(g.Goal-Voyage.Reservoir)/Route.Throughput(stage),"Work bypass");
                Console.WriteLine($"Policy {run} / island {stage+1}: {g.Time-start:F1}s, {g.Sold}/{g.Count}, {g.Contacts} contacts, {g.Turnovers-trips} sales, {g.Cash} tokens, {g.Ranks} ranks");
                Assert(g.Lit && g.Won==(stage==Route.Stops-1),"Stuck at "+g.X+" "+g.Z);
                if(g.Won) {
                    Console.WriteLine($"Full chart save {g.Save().Length:N0} characters");
                    Assert(g.Save().Length<470000,"Save budget");
                    Assert(g.NewSeason(),"Season");
                }
                else Cross(ref g,stage+1);
            }
            Assert(g.Season==1 && g.Port==0 && !g.Won && g.Ranks>100, "New season");
            Assert(g.Time>=7200 && (run!=0 || g.Time>=10800 && g.Time<13500),"Pacing");
            Audit(g);
            Console.WriteLine($"ROUTE {run}: {g.Time:F1}s, {TimeSpan.FromSeconds(g.Time)}, {g.Ranks} purchases");
        }
        Console.WriteLine("Passed.");
    }
}
