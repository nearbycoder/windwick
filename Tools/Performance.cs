using System;
using System.Diagnostics;
using System.IO;
using Windwick;

// No privileged state access. A previous build can generate the input file so
// current and baseline code read exactly the same restored fields and cargo.
static class Performance
{
    static long checksum;
    static void Sample(string label,int count,Func<int,int> action)
    {
        for(int j=0;j<Math.Min(count,5);j++) checksum+=action(j);
        double[] times=new double[5];
        long bytes=0;
        var timer=new Stopwatch();
        for(int pass=0;pass<times.Length;pass++) {
            GC.Collect();
            long before=GC.GetAllocatedBytesForCurrentThread();
            timer.Restart();
            for(int i=0;i<count;i++) checksum+=action(i);
            timer.Stop();
            bytes+=GC.GetAllocatedBytesForCurrentThread()-before;
            times[pass]=timer.Elapsed.TotalMilliseconds;
        }
        Array.Sort(times);
        Console.WriteLine($"{label,-14} {count,7} calls   {times[2],9:F3} ms   {bytes/(5*count),10} B/call");
    }
    static Voyage Campaign()
    {
        var g=new Voyage();
        var pilot=new Pilot();
        for(int p=0;p<54;p++) {
            if(p>0) {
                var sail=new Crossing(p);
                for(int t=0;t<18000 && !sail.Drive(g);t++) {}
                if(g.Port!=p || g.Afloat) throw new Exception("Missed pier");
            }
            for(int t=0;t<80000 && !g.Lit;t++) {
                pilot.Equip(g); g.Step(pilot.Drive(g));
            }
            if(!g.Lit) throw new Exception("Missed beacon");
        }
        return g;
    }
    public static void Run(string path)
    {
        if(!File.Exists(path)) File.WriteAllText(path,Campaign().Save());
        var data=File.ReadAllText(path);
        var g=Voyage.Load(data);
        if(g==null || !g.Won || g.Save()!=data) throw new Exception("Full save failed exact round trip");
        Console.WriteLine($"Ports {g.Lights}, ticks {g.Ticks}, save {data.Length} characters");
        Sample("save",12,i=>g.Save().Length);
        Sample("load",8,i=>Voyage.Load(data).LifetimeSold);
        Sample("shore",400000,i=>Voyage.Navigable((i*137)%1500-139,(i*53)%1149-149,3) ? 1:0);
        Sample("walk",240000,i=>g.Coast.Walkable(i%107-53,(i*153)%111-16) ? 1:0);
        Sample("selection",3000,i=>g.FindPatch(false));
        Sample("cut empty",30000,i=>{ g.Step(new Controls{Heading=i%360,Trim=true,Pull=true}); return g.Cut; });
        Sample("courser",270,i=>{
            var c=Coastline.At(i%54);
            return new Fairway(c.CX,c.DockZ,(i*17+11)%54).Count;
        });
        Sample("ledger",10000,i=>g.Unclaimed+g.Orders+g.Tickets+g.Shipments);
        Console.WriteLine("Result "+checksum);
    }
}
