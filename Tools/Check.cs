using System;
using Windwick;

static class Check
{
    static void Assert(bool ok,string message) { if(!ok) throw new Exception(message); }
    static void Audit(Voyage g)
    {
        int[] beds=new int[4];
        int value=0,order=0,packed=0;
        for(int i=0;i<g.Cells;i++) {
            beds[(int)g.State(i)]++;
            if(g.Coast.Plot[i]) { if(g.State(i)==Bed.Delivered) order++; if(g.State(i)==Bed.Packed) packed++; }
            if(g.State(i)==Bed.Packed) value+=g.Value(i);
        }
        Assert(order==g.OrderSold && packed==g.OrderPacked && (!g.Paid(g.Port) || order>=Voyage.Target(g.Port)),"Order accounting");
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
    static void TurnCheck()
    {
        foreach(bool left in new[]{false,true})
        foreach(float yaw in new[]{0f,30,90,177,229,315}) {
            var g=new Voyage();
            for(int i=0;i<130;i++) g.Step(new Controls{Z=1});
            var t=new RowTurn(g,yaw,left);
            float x=g.X,z=g.Z;
            int steps=0;
            while(true) {
                var c=new Controls();
                bool last=t.Apply(g,ref c);
                float beforeX=g.X,beforeZ=g.Z;
                g.Step(c);
                Assert(++steps<=65 && g.Distance(beforeX,beforeZ)<=g.WalkingSpeed*Voyage.Tick+.001f,"Turn speed");
                if(last) break;
            }
            Assert(Math.Abs(g.Distance(x,z)-(g.Radius*2-.12f))<.002f,"Swath overlap");
            Assert(Math.Abs((g.Heading-yaw+720)%360-180)<.02f && g.Cut==0 && g.Sold==0,"Turn heading");
        }
        Console.WriteLine("12 headland turns completed within 2 mm of the intended lane.");
    }
    static void Orders()
    {
        var g=new Voyage();
        for(int i=0;i<Route.Stops;i++) {
            var coast=Coastline.At(i);
            Assert(Voyage.Target(i)>90 && coast.Plots<coast.Beds/2 && !g.Claim(i),"Empty order");
        }
        g.TrackModule(Module.Head);
        g=Voyage.Load(g.Save());
        Assert(g.GoalModule==0 && !g.Buy(Module.Head) && g.Ranks==0,"Watch only");
        Assert(!g.Claim(-1) && !g.Claim(54),"Invalid order");
        for(int j=0;j<Voyage.KitGates.Length;j++) Assert(!g.Fit((Voyage.Kit)j) && !g.Switch((Voyage.Kit)j),"Locked parts");
        var pilot=new Pilot{FinishField=true};
        for(int i=0;i<50000 && !g.CanClaim(0);i++) {
            pilot.Equip(g);
            g.Step(pilot.Drive(g));
            if(g.OrderSold<Voyage.Target(0)) Assert(!g.Claim(0),"Packed order is not delivered");
        }
        Assert(g.CanClaim(0) && g.GoalModule==-1,"Ready to pay and watch cleared");
        Cross(ref g,1,true);
        int before=g.Cash;
        Assert(g.Claim(0) && g.Cash==before+Voyage.Fee(0) && !g.Claim(0),"Remote payment");
        g=Voyage.Load(g.Save());
        Cross(ref g,0,true);
        Assert(g.Paid(0) && !g.Claim(0) && g.Orders==1,"Order duplication");
        Console.WriteLine($"54 plots. Kitehaven paid {Voyage.Fee(0)} once for {Voyage.Target(0)} requested deliveries.");
    }
    static void StraightRows()
    {
        var g=new Voyage();
        var row=new RowDrive(g,0);
        var input=new Controls {Trim=true,X=1};
        Assert(!row.Apply(g,ref input),"Manual takeover");
        input=new Controls();
        Assert(!row.Apply(g,ref input),"Released cutter");
        void Drive(bool pull) {
            for(int t=0;t<3000;t++) {
                var c=new Controls { Trim=true, Pull=pull, Pace=true };
                if(!row.Apply(g,ref c)) return;
                g.Step(c);
            }
            throw new Exception("Missed row end");
        }
        Drive(false);
        Assert(g.Z>g.Length-2 && g.Z<g.Length && row.Cuttings(g)>55 && g.X==0,"First straight row "+g.Z);
        var turn=new RowTurn(g,0,false);
        for(int i=0;i<200;i++) {
            var c=new Controls();
            bool done=turn.Apply(g,ref c);
            g.Step(c); if(done) break;
        }
        row=new RowDrive(g,180); Drive(false);
        int light=0,dark=0;
        var restored=Voyage.Load(g.Save());
        for(int j=0;j<g.Cells;j++) if(g.State(j)!=Bed.Growing) {
            if(g.AgainstGrain(j)) dark++; else light++;
            Assert(g.AgainstGrain(j)==restored.AgainstGrain(j),"Lost stripes");
        }
        Assert(dark>40 && light>40 && g.Z<Voyage.DeckCenter-Voyage.DeckDepth,$"Two-tone rows {dark} {light} {g.X} {g.Z}");
        g=new Voyage(); row=new RowDrive(g,0); Drive(true);
        Assert(g.Bag==g.Capacity && g.Z<g.Length-2,"Full catcher stop");
        Console.WriteLine($"Row stops and saved stripes passed ({light} light, {dark} dark).");
    }
    static void PacketTests()
    {
        var g=new Voyage();
        var pilot=new Pilot{FinishField=true};
        g.TrackKit(Voyage.Kit.Extension);
        g=Voyage.Load(g.Save());
        Assert(g.SavingsTarget==48000 && !g.Fit(Voyage.Kit.Extension),"Watch a locked kit");
        g.TrackModule(Module.Bee);
        Assert(g.SavingsTarget==g.Price(Module.Bee) && g.GoalKit<0,"Exclusive goals");
        Assert(!g.TakeCase() && !g.ReturnCase() && !g.PaintBoat(1),"Early cargo");
        for(int p=0;p<Voyage.Stages;p++) {
            var c=Coastline.At(p);
            for(int j=0;j<3;j++) {
                int id=c.Stubs[j];
                Assert(c.Soil[id] && Array.IndexOf(c.Stubs,id)==j,"Ticket placement");
            }
        }
        for(int i=0;i<50000 && !g.Lit;i++) { pilot.Equip(g); g.Step(pilot.Drive(g)); }
        Assert(g.Tickets==1 && g.NextStub()<0 && g.PaintBoat(1),"First paint");
        int before=g.Cash;
        Assert(g.TakeCase() && !g.TakeCase() && g.ReturnCase() && g.Cash==before,"Cancel at origin");
        Assert(g.TakeCase() && g.Destination==1 && g.Recipient==1,"Case course");
        Cross(ref g,2,true);
        Assert(g.Destination==1 && !g.ReturnCase() && !g.TakeCase() && g.Parcel==0 && g.Cash==before,"Detour");
        Cross(ref g,1,true);
        Assert(g.Shipments==1 && g.Parcel==-1 && g.Cash==before+Voyage.Shipping(0) && g.Lights==1,"Receive");
        Cross(ref g,0);
        Assert(g.Hull==1 && !g.TakeCase() && g.Cash==before+Voyage.Shipping(0),"No repeat");
        Assert(g.SeaTicks>0 && g.SeaTicks<g.SeasonTicks && g.Metres>400,"Ship log");
        Console.WriteLine("162 ticket sites, detour, return, delivery and repeat-visit checks passed.");
    }
    static void SailEveryRoute()
    {
        int arrivals=0;
        for(int p=0;p<Route.Stops;p++)
        {
            var origin=new Voyage();
            if(p!=0) Cross(ref origin,p);
            for(int t=0;t<300 && !origin.Board();t++) origin.Step(new Controls{Z=-1,Run=true});
            Assert(origin.Afloat,"Departure");
            string save=origin.Save();
            for(int q=0;q<Route.Stops;q++)
            {
                if(q==p) continue;
                var copy=Voyage.Load(save);
                var helm=new Navigator(copy,q);
                int n=0;
                while(!helm.Steer(copy) && ++n<11500) {}
                if(!copy.Afloat || copy.Speed!=0 || copy.Dock!=q || copy.Lights!=0 || copy.LifetimeSold!=0)
                    throw new Exception($"Assist {p} to {q} stopped at {copy.BoatX}, {copy.BoatZ} after {n}");
                arrivals++;
            }
            Console.WriteLine($"Drove {arrivals} assisted passages.");
        }
    }
    static void RouteAllocation()
    {
        for(int i=0;i<Route.Stops;i++) {
            var c=Coastline.At(i);
            new Fairway(c.CX,c.DockZ,(i+1)%Route.Stops);
        }
        int legs=0;
        double metres=0;
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<Route.Stops;i++)
        for(int j=0;j<Route.Stops;j++) {
            if(i==j) continue;
            var c=Coastline.At(i);
            var route=new Fairway(c.CX,c.DockZ,j);
            legs+=route.Count; metres+=route.Remaining(c.CX,c.DockZ);
        }
        long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
        Console.WriteLine($"Route allocations {bytes:N0} bytes, {legs:N0} legs, {metres:N3} m");
    }
    static void Boundaries()
    {
        bool Sea(float x,float z,float pad) {
            if(!(x>=-140 && x<=1370 && z>=-150 && z<=1000)) return false;
            for(int p=0;p<Voyage.Stages;p++) {
                var c=Coastline.At(p);
                float dx=x-c.CX,dz=z-c.CZ;
                if(Math.Abs(dx)>80 || Math.Abs(dz)>80) continue;
                if(c.Edge(dx,dz)<4.65f+pad || Math.Abs(dx)<2.7f+pad && z>c.DockZ+1.65f-pad && dz<0) return false;
            }
            return true;
        }
        bool Foot(Coastline c,float x,float z) {
            if(Math.Abs(x)<1.14f && z>=Coastline.Pier-3.12f && z<-6) return true;
            float dz=z-c.Mid;
            bool Near(float a,float b,float d) => (x-a)*(x-a)+(dz-b)*(dz-b)<d*d;
            if(c.Edge(x,dz)>=-.46f || Near(c.TowerX,c.Mid+4.75f,2.74f) || Near(c.MillX,c.MillZ,2.22f)) return false;
            foreach(var t in c.Trees) if(Near(t.x,t.z,.44f)) return false;
            return true;
        }
        var rng=new Random(722);
        for(int p=0;p<Voyage.Stages;p++) {
            var c=Coastline.At(p);
            for(int j=0;j<5000;j++) {
                float x=(float)(rng.NextDouble()*130-65), z=(float)(rng.NextDouble()*130-65);
                if(j%3==0) {
                    double angle=j*.127;
                    float r=c.Radius(angle)+(j%11)-2;
                    x=r*(float)Math.Cos(angle); z=r*(float)Math.Sin(angle);
                }
                if(j%5==0) { x=(j%31-15)*.274f; z=Coastline.Berth-c.Mid+(j%19-9)*.39f; }
                Assert(c.Walkable(x,z+c.Mid)==Foot(c,x,z+c.Mid),"Changed foot collision");
                x+=c.CX; z+=c.CZ;
                Assert(Voyage.Navigable(x,z,j%8)==Sea(x,z,j%8),"Changed harbor collision");
            }
        }
        Console.WriteLine("270,000 sea and 270,000 foot collisions match exhaustive checks.");
    }
    // The regular policies always visit ports in chart order. Vary the order
    // within each district, force different last relays and exercise saves
    // while the pilot is underway. Only the pilot's inputs can advance play.
    static void Tour(int seed)
    {
        var rng=new Random(5100+seed);
        var g=new Voyage();
        var pilot=new Pilot();
        int[] ports=new int[Route.Stops];
        for(int i=0;i<ports.Length;i++) {
            int first=i/Route.Legs*Route.Legs;
            int j=i==0 ? 0 : rng.Next(Math.Max(1,first),i+1);
            ports[i]=ports[j]; ports[j]=i;
        }
        int last=ports.Length-1, finish=last-seed%Route.Legs;
        for(int i=last-Route.Legs+1;i<=last;i++)
            if(ports[i]==finish) { ports[i]=ports[last]; ports[last]=finish; break; }
        for(int i=0;i<ports.Length;i++) {
            if(i>0) Cross(ref g,ports[i],i%Route.Legs==1);
            Assert(!g.Lit && !g.Won && g.Lights==i,"Unexpected lit island on tour");
            bool walk=rng.Next(5)==0;
            pilot.FinishField=(i+seed)%Route.Legs==0;
            for(int t=0;t<150000 && !g.Lit;t++) {
                pilot.Equip(g);
                var input=pilot.Drive(g);
                if(walk) input.Run=false;
                g.Step(input);
                if(t==300 && pilot.FinishField)
                    g=Voyage.Load(g.Save())??throw new Exception("Tour field reload");
            }
            Assert(g.Lit && g.Lights==i+1 && g.Won==(i==last),$"Tour {seed+1} stalled at {g.Title}");
            Assert(!pilot.FinishField || g.Sold==g.Count,"Incomplete tour sweep");
            Audit(g);
        }
        Console.WriteLine($"Tour {seed+1,2}: {g.Lights} lights, {g.Sweeps} sweeps, {g.Title}, {g.Time:F1}s");
    }

    static void Main(string[] args)
    {
        if(Array.IndexOf(args,"--tours")>=0) {
            for(int i=0;i<20;i++) Tour(i);
            return;
        }
        if(Array.IndexOf(args,"--performance")>=0) { Performance.Run("Local/Performance.save"); return; }
        if(Array.IndexOf(args,"--routes")>=0) { RouteAllocation(); return; }
        if(Array.IndexOf(args,"--sail")>=0) { SailEveryRoute(); return; }
        foreach(int cap in new[]{90,180,1050,2205,6120,156000}) {
            Assert(Voyage.GaugeStep(0,cap)==0 && Voyage.GaugeStep(cap,cap)==50,"Gauge limits");
            int prev=0;
            for(int n=1;n<cap;n++) {
                int next=Voyage.GaugeStep(n,cap);
                Assert(next>=prev && next>0 && next<50,"False full or empty gauge");
                prev=next;
            }
        }
        var meter=new FrameMeter();
        for(int i=0;i<40;i++) meter.Record(.02);
        Assert(meter.Label.StartsWith("50 fps"),"Frame average");
        meter.Reset();
        for(int i=0;i<25;i++) meter.Record(.02);
        meter.Record(.25);
        Assert(meter.Label.StartsWith("35 fps") && meter.Label.Contains("250"),"Uncapped frame peak");
        Voyage.CheckAntenna();
        Boundaries();
        TurnCheck();
        Orders();
        Refinements();
        PacketTests();
        StraightRows();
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
        for(int run=0;run<6;run++)
        {
            Voyage g=new Voyage();
            var pilot=new Pilot();
            pilot.FinishField=run==3 || run==4;
            int purchases=0;
            bool dispatched=false,thresholdSent=false;
            for(int stage=0;stage<Route.Stops;stage++)
            {
                float start=g.Time;
                int trips=g.Turnovers;
                if(g.Variety>0) {
                    int target=g.FindPatch(false,cropOnly:true);
                    Assert(target>=0 && g.Breed(target)==g.Variety && g.State(target)==Bed.Growing,"Quota tracking");
                }
                for(int t=0;t<200000 && !g.Lit;t++)
                {
                    if(run==4 || run==5) {
                        if(g.CanClaim(stage)) Assert(g.Claim(stage) && !g.Claim(stage),"Double pay");
                        for(int k=0;k<Voyage.KitGates.Length;k++) {
                            var part=(Voyage.Kit)k;
                            if(g.Fitted(part)) continue;
                            int cash=g.Cash;
                            bool buy=g.Available(part) && cash>=Voyage.KitCosts[k];
                            g.TrackKit(part);
                            Assert(g.Fit(part)==buy,"Gate mismatch");
                            if(!buy) break;
                            Assert(g.GoalKit==-1 && g.On(part) && g.Cash==cash-Voyage.KitCosts[k] && !g.Fit(part),"Kit price");
                            Assert(g.Switch(part) && !g.On(part) && g.Switch(part) && g.On(part),"Kit switches");
                            Audit(g);
                        }
                    }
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
                    if(run==4 && !thresholdSent && g.On(Voyage.Kit.Express) && g.InFlight==0 && g.Bag*2>=g.Capacity &&
                        g.Bag<g.Capacity && !g.SendFinal && !g.NearPress) {
                        var early=Voyage.Load(g.Save());
                        var slow=Voyage.Load(g.Save());
                        int count=early.Bag, quote=early.BagWorth;
                        early.CycleDispatch(); slow.CycleDispatch();
                        Assert(slow.Switch(Voyage.Kit.Express),"Express motor");
                        early.Step(new Controls()); slow.Step(new Controls());
                        Assert(early.InFlight==count && early.FlightWorth==quote && slow.InFlight==count &&
                               Math.Abs(early.Transit-slow.Transit*.6f)<.0001f,"Half load and express time");
                        Audit(early); thresholdSent=true;
                    }
                    if(run==4 && !dispatched && g.SendFinal && g.InFlight==0 && g.Bag<g.Capacity && !g.NearPress) {
                        var active=Voyage.Load(g.Save()); var idle=Voyage.Load(g.Save());
                        int bag=g.Bag;
                        Assert(idle.Switch(Voyage.Kit.Dispatch),"Switch dispatch");
                        active.Step(new Controls()); idle.Step(new Controls());
                        Assert(active.InFlight==bag && idle.InFlight==0 && idle.Bag>=bag,"Finish load switch");
                        Console.WriteLine($"Dispatch switch sent {bag} without a manual Send action.");
                        dispatched=true;
                    }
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
                if(pilot.FinishField)
                {
                    Assert(g.Sold==g.Count && g.Sweeps==stage+1 && g.CleanSweep(stage),"Missed a cutting");
                    int paint=Array.IndexOf(Voyage.SweepGoals,g.Sweeps);
                    if(paint>0) Assert(g.Paint(paint),"Paint not available");
                }
                Assert(g.FindPatch(false,cropOnly:true)==-1,"Stale crop goal");
                Assert(g.Lit && g.Won==(stage==Route.Stops-1),"Stuck at "+g.X+" "+g.Z);
                if(run>=4) {
                    Assert(g.Shipments==stage && g.TakeCase() && !g.TakeCase(),"One shipment per island");
                    if(g.Won) Cross(ref g,0);
                }
                if(g.Won) {
                    Assert(g.BestTicks>0 && g.FinishTicks==g.BestTicks && g.FinishTicks<=g.Ticks,"Season clock");
                    if(run>=4) {
                        Assert(g.Shipments==54 && g.FinishTicks<g.Ticks,"Return circuit");
                        for(int k=0;k<Voyage.KitGates.Length;k++) Assert(g.On((Voyage.Kit)k),"Kit skipped");
                        Console.WriteLine($"All shipments signed. Last lamp at {g.FinishTicks/50f:F1}s, {g.Tickets} complete tickets.");
                    }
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
                    if(run==3) {
                        int expected=g.Unclaimed, cash=g.Cash;
                        Assert(expected>0 && g.ClaimAll()==expected && g.Cash==cash+expected,"Settle pending");
                        Assert(g.Orders==54 && g.ClaimAll()==0 && g.Unclaimed==0,"Duplicate settlement");
                        Audit(g);
                        Console.WriteLine($"Batch settlement paid {expected:N0} once.");
                    }
                    if(run==5) {
                        Assert(g.Orders>0 && g.On(Voyage.Kit.Propeller),"Accelerated kit route");
                        Console.WriteLine($"Rush route claimed {g.Orders} orders, all eight kits");
                    }
                    if(run==4) {
                        var fitted=Voyage.Load(g.Save());
                        fitted.ReverseHitch();
                        fitted.CycleDispatch();
                        fitted=Voyage.Load(fitted.Save());
                        Assert(fitted.DispatchAt==50 && fitted.WingOffset<0,"Left side and early load");
                        fitted.ReverseHitch();
                        foreach(int threshold in new[]{75,90,100}) {
                            fitted.CycleDispatch();
                            Assert(fitted.DispatchAt==threshold,"Dispatch threshold");
                        }
                        float reach=fitted.WorkingReach;
                        Assert(fitted.Switch(Voyage.Kit.Skirts) && Math.Abs(reach-fitted.WorkingReach-.85f)<.001f,"Skirts");
                        Assert(fitted.WingOffset>fitted.Radius && fitted.Switch(Voyage.Kit.Wing) && fitted.WingOffset==0,"Offset");
                        var trip=new Crossing(1);
                        for(int i=0;i<5000 && !fitted.Afloat;i++) trip.Drive(fitted);
                        Assert(fitted.Afloat && fitted.Won,"Post-game cruise");
                        var plain=Voyage.Load(fitted.Save());
                        Assert(plain.Switch(Voyage.Kit.Propeller),"Prop saved");
                        for(int i=0;i<40;i++) { fitted.Helm(0,1,true); plain.Helm(0,1,true); }
                        Assert(Math.Abs(fitted.Speed/plain.Speed-1.65f)<.001f,"Prop acceleration");
                        Assert(dispatched && thresholdSent && g.Orders==54 && g.On(Voyage.Kit.Propeller),"Work orders complete");
                        var post=Voyage.Load(g.Save());
                        for(int i=0;i<220 && post.Z<5;i++) post.Step(new Controls { Z=1,Heading=0 });
                        float reach2=post.ScoutReach, batch=post.IntakeBatch;
                        Assert(post.Switch(Voyage.Kit.Range) && Math.Abs(reach2-post.ScoutReach-2.4f)<.001f,"Antenna");
                        Assert(post.Switch(Voyage.Kit.Turbine) && post.IntakeBatch*2==batch,"Impeller");
                        Assert(post.PlacePost(),"Open ground deployment");
                        float d=post.Distance(post.PostX,post.PostZ);
                        Assert(d>1.39f && d<1.42f && post.Coast.Walkable(post.PostX,post.PostZ),"Portable press spacing");
                        Audit(post);
                        Console.WriteLine("54 orders, all eight paid kits active, all plots delivered");
                    }
                    if(run==4) {
                        var bench=Voyage.Load(g.Save());
                        Cross(ref bench,1);
                        bench.ChangeTool();
                        float span=bench.Radius;
                        Assert(bench.Switch(Voyage.Kit.Extension) && Math.Abs(bench.Radius-span*.90f)<.001f,"Extended deck");
                    }
                    if(pilot.FinishField) Assert(g.Tickets==54 && g.PaintBoat(7),"Missing tickets");
                    Assert(g.NewSeason() && (run==2 || g.AutoBag),"Season");
                }
                else Cross(ref g,stage+1);
            }
            Assert(g.Shipments==0 && g.BestTicks>0 && g.SeasonTicks==0 && !g.CanLoad,"Fresh season");
            if(pilot.FinishField) Assert(g.Tickets==54 && g.Hull==7,"Lost album");
            if(run==4) for(int r=0;r<Route.Regions;r++) Assert(g.Pennant(r),"Season lost pennant");
            if(run==4) Assert(g.Orders==0 && g.On(Voyage.Kit.Wing) && !g.Claim(0),"Reset orders only");
            if(pilot.FinishField) Assert(g.Finish==7 && g.Sweeps==54,"Season lost paints");
            Assert(g.Season==1 && g.Port==0 && !g.Won && g.Ranks>100, "New season");
            Assert(g.Time>=7200 && (run!=0 && run!=5 || g.Time>=10800 && g.Time<13500),"Pacing");
            Audit(g);
            Console.WriteLine($"ROUTE {run}: {g.Time:F1}s, {TimeSpan.FromSeconds(g.Time)}, {g.Ranks} ranks, {g.Bagger} add-ons");
        }
        Console.WriteLine("Passed.");
    }
}

// Test-only fixture. Compare the actual collection pass with a circle at nine
// positions within one bed. Seed one row at a time to stay below bag capacity.
namespace Windwick
{
    public sealed partial class Voyage
    {
        internal static void CheckAntenna()
        {
            const float reach=9.52f;
            int tested=0;
            foreach(float dx in new[]{-.49f,0f,.49f})
            foreach(float dz in new[]{-.49f,0f,.49f})
            for(int row=-24;row<=24;row++) {
                var g=new Voyage(53,0);
                int mid=g.Depth/2*g.Width+g.Width/2;
                float x=g.BedX(mid)+dx*Pitch, z=g.BedZ(mid)+dz*Pitch;
                int first=mid+row*g.Width-24;
                for(int i=first;i<first+49;i++) {
                    if(!g.Planted(i)) continue;
                    g.field[i]=Bed.Loose;
                    g.Loose++;
                }
                g.Sweep(x,z,reach,true,g.Capacity,Handler.Courier);
                for(int i=first;i<first+49;i++) {
                    if(!g.Planted(i)) continue;
                    float a=g.BedX(i)-x,b=g.BedZ(i)-z;
                    var expected=a*a+b*b<=reach*reach ? Bed.Packed : Bed.Loose;
                    if(g.field[i]!=expected) throw new Exception("Antenna missed its advertised radius");
                    tested++;
                }
            }
            if(tested<15000) throw new Exception("Missing antenna fixture beds");
            Console.WriteLine($"Antenna reach checked at {tested} bed positions");
        }
    }
}
