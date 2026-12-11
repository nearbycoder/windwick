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
        Assert(value==g.PackedValue && beds[1]==g.Loose && beds[2]==g.Bag+g.InFlight && beds[3]==g.Sold,"Conservation");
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
    static void DeckTests()
    {
        foreach(int heading in new[]{0,36,90,155,180,270,307})
        {
            var g=new Voyage();
            for(int i=0;i<130;i++) g.Step(new Controls { Z=1 });
            double a=heading*Math.PI/180, dx=Math.Sin(a),dz=Math.Cos(a);
            g.Step(new Controls { Heading=heading, Trim=true });
            int count=0;
            for(int i=0;i<g.Cells;i++)
            {
                double x=g.BedX(i)-g.X,z=g.BedZ(i)-g.Z;
                bool inside=Math.Abs(x*dz-z*dx)<=g.Radius &&
                    Math.Abs(x*dx+z*dz-Voyage.DeckCenter)<=Voyage.DeckDepth;
                if(inside) count++;
                Assert((g.State(i)==Bed.Loose)==inside,"Deck footprint at "+heading);
            }
            Assert(g.Loose==count && count>0 && g.Bag==0,"Clippings left on turf");
            for(int i=0;i<30;i++) g.Step(new Controls{Heading=heading,Trim=true});
            Assert(g.Cut==count,"Double mow");
            for(int i=0;i<30;i++) g.Step(new Controls{Heading=heading,Pull=true});
            Assert(g.Loose==0 && g.Bag==count && g.Cash==0,"Brush pickup");
        }
        Console.WriteLine("Seven deck headings and separate pickup passed.");
    }
    static void BaggerTests()
    {
        var g=new Voyage();
        var pilot=new Pilot();
        g.ToggleBagger();
        Assert(!g.AutoBag && !g.FitBagger(),"Free linkage");
        for(int island=0;island<3;island++)
        {
            if(island>0) Cross(ref g,island);
            for(int t=0;!g.Lit && t<90000;t++)
            {
                while(g.Shortfall>=0 && g.Buy((Module)g.Shortfall)) {}
                g.Step(pilot.Drive(g));
            }
            Assert(g.Lit && g.Bagger==0,"No automatic purchase");
            if(island<2) Assert(!g.FitBagger(),"Linkage locked");
        }
        int cash=g.Cash;
        Assert(g.FitBagger() && g.AutoBag && cash-g.Cash==Voyage.LinkCost,"Link cost");
        Assert(!g.FitBagger() && g.Cash==cash-Voyage.LinkCost,"Compactor locked");
        Cross(ref g,3);
        // Isolate the clutch from the courier with a saved paired trial.
        var manual=Voyage.Load(g.Save());
        manual.ToggleBagger();
        manual=Voyage.Load(manual.Save());
        Assert(!manual.AutoBag && g.AutoBag,"Link switch saved");
        int brush=0,plain=0;
        g.Changed=(i,b,h)=>{ if(b==Bed.Packed && h==Handler.Mower) brush++; };
        manual.Changed=(i,b,h)=>{ if(b==Bed.Packed && h==Handler.Mower) plain++; };
        for(int i=0;i<215;i++)
        {
            var c=new Controls{Z=1,Trim=true};
            g.Step(c); manual.Step(c);
        }
        Assert(brush>0 && plain==0 && g.Cut==manual.Cut,"Single button bagging");
        Assert(g.Loose==0,"Fitted chute leaves no fresh clippings");
        Console.WriteLine($"Chute captured {brush} fresh cuttings.");
        Audit(g); Audit(manual);
        Console.WriteLine("Optional bagger, payment, save and one-button pickup passed.");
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
    static void CourierTests()
    {
        var g=new Voyage(); var pilot=new Pilot();
        for(int i=0;g.InFlight==0 && i<80000;i++) {
            if(g.Lit) Cross(ref g,g.Port+1);
            pilot.Equip(g); g.Step(pilot.Drive(g));
        }
        Assert(g.InFlight>0 && g.Bag<g.Capacity,"Dispatch frees catcher");
        int load=g.InFlight, sold=g.Sold, cash=g.Cash, amount=g.FlightWorth;
        Assert(g.BagWorth==0 && amount==g.PackedValue+g.PackedValue/5,"Bonus at dispatch");
        for(int i=0;i<52;i++) g.Step(pilot.Drive(g));
        Assert(g.InFlight==load && g.Bag>0 && g.Sold==sold && g.Cash==cash,"Mow through flight");
        Audit(g); g=Voyage.Load(g.Save());
        int bag=g.Bag;
        for(int t=0;g.InFlight>0 && t<300;t++) g.Step(new Controls());
        Assert(g.Sold-sold==load && g.Bag>=bag && g.InFlight==0,"Independent cargo");
        Assert(g.Cash==cash+amount && g.FlightWorth==0,"Quote matches actual payment");
        var accounts=new Voyage();
        for(int t=0;t<80000 && !accounts.HarvestReady;t++) accounts.Step(pilot.Drive(accounts));
        Assert(accounts.Buy(Module.Bee) && accounts.Buy(Module.Bee),"Saved up for courier");
        Cross(ref accounts,1);
        for(int t=0;t<8000 && accounts.InFlight==0;t++) accounts.Step(pilot.Drive(accounts));
        Assert(accounts.InFlight>0,"Loaded courier");
        int expected=accounts.FlightWorth;
        Assert(accounts.Buy(Module.Satchel),"Capacity change");
        accounts=Voyage.Load(accounts.Save());
        int before=accounts.Cash;
        for(int t=0;t<300&&accounts.InFlight>0;t++) accounts.Step(new Controls());
        Assert(accounts.Cash-before==expected,"Lost full-load bonus");
        Console.WriteLine($"Saved full-load quote {expected} paid after upgrade.");
        Audit(g);
        Console.WriteLine($"Courier carried {load}, catcher refilled by {bag} before landing.");
    }
    static void FinishTests()
    {
        var g=new Voyage();
        var p=new Pilot {FinishField=true};
        Assert(Array.IndexOf(g.Pins,g.FindPatch(true))>=0,"Find a missing contact");
        Assert(!g.Paint(1) && !g.Paint(-1) && !g.Paint(12),"No unearned paint");
        Assert(!g.Refit() && g.Cash==0,"No free refit");
        for(int t=0;!g.Lit && t<50000;t++)
        {
            if(!g.Equipped && g.Cash>=g.RefitCost) {
                int start=g.Cash, amount=g.RefitCost;
                Assert(g.Refit() && g.Equipped && g.Cash==start-amount,"Exact price for all ranks");
            }
            g.Step(p.Drive(g));
        }
        Assert(g.Lit && g.Sold==g.Count && g.FindPatch(false)<0,"Every bed reachable");
        Audit(g);
        Assert(g.CleanSweep(0) && g.Sweeps==1 && g.Paint(1) && !g.Paint(2),"Paint reward");
        Console.WriteLine($"Finished {g.Sold}/{g.Count} including edge patches.");
        Cross(ref g,1);
        g=Voyage.Load(g.Save());
        Assert(g.Finish==1 && g.Sweeps==1 && g.CleanSweep(0) && g.PressedAt(0)==Coastline.At(0).Beds,"Saved sweep and paint");
        int cash=g.Cash, cost=g.RefitCost;
        var other=Voyage.Load(g.Save());
        while(other.Shortfall>=0 && other.Buy((Module)other.Shortfall)) {}
        Assert(cost>0 && g.Refit() && g.Cash==other.Cash && g.Cash==cash-cost && g.Ranks==other.Ranks && !g.Refit(),"Refit matches individual purchases");
        Console.WriteLine($"Workshop exact refit {cost} tokens.");
    }
    static void HelmTests()
    {
        var g=new Voyage();
        int selected=g.Destination;
        g.CycleDestination(); Assert(g.Destination==selected+1,"Cycling chart");
        var chart=new Fairway(g.Coast.CX,g.Coast.DockZ,53);
        var end=Coastline.At(53);
        float x=end.CX-g.Coast.CX,z=end.DockZ-g.Coast.DockZ;
        Assert(chart.Remaining(g.Coast.CX,g.Coast.DockZ)>=Math.Sqrt(x*x+z*z)-.001,"Course distance");
        for(int t=0;!g.Board() && t<400;t++) g.Step(new Controls{Z=-1});
        for(int t=0;t<80;t++) g.Helm(0,1,true);
        Assert(g.Speed>14,"Launch acceleration");
        float start=g.BoatZ;
        for(int t=0;t<20;t++) g.Helm(0,1,true,true);
        Assert(g.Speed==0 && start-g.BoatZ<3,"Brake distance");
        Console.WriteLine($"Launch stops in {start-g.BoatZ:F2} m from 16 m/s.");
    }
    static void Refinements()
    {
        Assert(Route.Dispatches.Length==Voyage.Stages && Array.TrueForAll(Route.Dispatches,s=>s.Length<=150),"Port dispatch coverage");
        int Skips(bool pace)
        {
            var g=new Voyage();
            for(int i=0;i<3;i++) g.Step(new Controls{X=1});
            for(int i=0;g.Z<18 && i<650;i++) g.Step(new Controls{Trim=true,Run=true,Z=1,Pace=pace});
            int n=0;
            for(int i=0;i<g.Cells;i++)
                if(g.Planted(i) && Math.Abs(g.BedX(i)-g.X)<=g.Radius && g.BedZ(i)<18 && g.State(i)==Bed.Growing) n++;
            Assert(g.Z>=18 && g.Time>=(g.Cut-Voyage.Reservoir)/g.FieldRate,"Governor speed");
            return n;
        }
        BaggerTests();
        CourierTests();
        FinishTests();
        HelmTests();
        int raw=Skips(false),assisted=Skips(true);
        Console.WriteLine($"Missed beds at sprint {raw}, with pace {assisted}");
        Assert(raw>0 && assisted==0,"Clean row");
    }
    static void CheckRoutes()
    {
        int checkedRoutes=0;
        for(int start=0;start<Voyage.Stages;start++)
        for(int dest=0;dest<Voyage.Stages;dest++)
        {
            if(start==dest) continue;
            float x=Coastline.At(start).CX,z=Coastline.At(start).DockZ;
            var route=new Fairway(x,z,dest);
            for(int k=0;k<route.Count;k++)
            {
                float dx=route.X[k]-x,dz=route.Z[k]-z;
                int samples=(int)(Math.Sqrt(dx*dx+dz*dz)*2)+1;
                for(int j=1;j<=samples;j++)
                    if(!Voyage.Navigable(x+dx*j/samples,z+dz*j/samples))
                        throw new Exception($"Blocked course {start} to {dest} at turn {k}");
                x=route.X[k]; z=route.Z[k];
            }
            Assert(x==Coastline.At(dest).CX && z==Coastline.At(dest).DockZ,"Pier coordinates");
            checkedRoutes++;
        }
        Console.WriteLine($"Checked {checkedRoutes} courses at half-metre spacing.");
    }
    static void Main(string[] args)
    {
        Refinements();
        if(Array.IndexOf(args,"--quick")>=0) return;
        CheckRoutes();
        var empty=new Voyage();
        Assert(!empty.NewSeason() && !empty.Buy(Module.Head) && !empty.Buy((Module)77),"Early actions");
        for(int i=0;i<10000;i++) empty.Step(new Controls {Z=1,Interact=true,Pull=true,Run=true,Send=true});
        Assert(!empty.Lit && empty.Cash==0 && empty.Cut==0,"Vacuum only");
        for(int i=0;i<10000;i++) empty.Step(new Controls {Trim=true,Heading=180,Z=-1,Interact=true});
        Assert(empty.Loose>0 && empty.Cash==0 && empty.Sold==0,"Trim only");
        for(int i=0;i<1000;i++) empty.Step(new Controls {X=-1,Z=0,Run=true,Interact=true});
        Assert(!empty.Lit && empty.Cash==0,"Empty sales");
        Audit(empty);
        DeckTests();
        GateTests();
        for(int run=0;run<4;run++)
        {
            Voyage g=new Voyage();
            var pilot=new Pilot();
            pilot.FinishField=run==3;
            int purchases=0;
            for(int stage=0;stage<Route.Stops;stage++)
            {
                float start=g.Time;
                int trips=g.Turnovers;
                for(int t=0;t<200000 && !g.Lit;t++)
                {
                    if(run!=2) pilot.Equip(g);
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
                if(run==3)
                {
                    Assert(g.Sold==g.Count && g.Sweeps==stage+1 && g.CleanSweep(stage),"Missed a cutting");
                    int paint=Array.IndexOf(Voyage.SweepGoals,g.Sweeps);
                    if(paint>0) Assert(g.Paint(paint),"Paint not available");
                }
                Assert(g.Lit && g.Won==(stage==Route.Stops-1),"Stuck at "+g.X+" "+g.Z);
                if(g.Won) {
                    Console.WriteLine($"Full chart save {g.Save().Length:N0} characters");
                    Assert(g.Save().Length<470000,"Save budget");
                    if(run!=2)
                    {
                        int cap=g.Capacity, cash=g.Cash;
                        Assert(g.Bagger==2 && g.AutoBag && !g.FitBagger() && g.Cash==cash,"Add-ons and repeat purchase");
                        // A completionist can spend the last payout before the
                        // relay. Exercise the same round trip in either order.
                        if(cash<g.Price(Module.Satchel)) {
                            Assert(g.Refund(Module.Satchel) && g.Capacity==cap-120,"Compactor refund");
                            Assert(g.Buy(Module.Satchel) && g.Capacity==cap && g.Cash==cash,"Compactor refit");
                        } else {
                            Assert(g.Buy(Module.Satchel) && g.Capacity==cap+120,"Compactor bonus");
                            Assert(g.Refund(Module.Satchel) && g.Capacity==cap && g.Cash==cash,"Compactor refund");
                        }
                    }
                    Assert(g.NewSeason() && (run==2 || g.AutoBag),"Season");
                }
                else Cross(ref g,stage+1);
            }
            if(run==3) Assert(g.Finish==6 && g.Sweeps==54,"Season lost paints");
            Assert(g.Season==1 && g.Port==0 && !g.Won && g.Ranks>100, "New season");
            Assert(g.Time>=7200 && (run!=0 || g.Time>=10800 && g.Time<13500),"Pacing");
            Audit(g);
            Console.WriteLine($"ROUTE {run}: {g.Time:F1}s, {TimeSpan.FromSeconds(g.Time)}, {g.Ranks} ranks, {g.Bagger} add-ons");
        }
        Console.WriteLine("Passed.");
    }
}
