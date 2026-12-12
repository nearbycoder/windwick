using System;
using System.IO;
using System.Security.Cryptography;

namespace Windwick
{
    public sealed partial class Voyage
    {
        // Offline integrity check for truncated saves and accidental edits.
        // Derive inventory, contacts and field progress from unique bed IDs.
        // Reuse the backing store, including for the checksum. The returned
        // string is independent of the scratch buffer and contains no slack.
        [ThreadStatic] static MemoryStream scratch;
        public string Save()
        {
            var stream=scratch??(scratch=new MemoryStream(16384));
            stream.SetLength(0);
            using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))
            using(var hash=SHA256.Create())
            {
                writer.Write(0x57494E39); writer.Write(Season); writer.Write(Port);
                writer.Write(Ticks); writer.Write(LifetimeSold); writer.Write(Turnovers);
                writer.Write(Cash); writer.Write(Lit);
                foreach(int v in level) writer.Write(v);
                writer.Write((byte)Bagger); writer.Write(AutoBag);
                writer.Write(X); writer.Write(Z); writer.Write(Heading);
                writer.Write(Gust); writer.Write(windCharge); writer.Write(Transit);
                writer.Write(manifest); writer.Write(flightCapacity);
                writer.Write(clean); writer.Write((byte)Finish);
                writer.Write(paid); writer.Write((ushort)pennants); writer.Write((byte)kits); writer.Write((byte)enabled); writer.Write((byte)(GoalModule+1));
                writer.Write(work); writer.Write(Special); writer.Write(PostUp);
                writer.Write(PostX); writer.Write(PostZ); writer.Write(RoverX); writer.Write(RoverZ);
                writer.Write(stroke); writer.Write(vacuum); writer.Write(bee); writer.Write(rover); writer.Write(active);
                for(int i=0;i<Cells;i++) writer.Write(split[i] ? (byte)4 : (byte)field[i]);
                for(int i=0;i<Packed;i++) writer.Write((ushort)cargo[i]);
                writer.Write(signals); writer.Write(Destination); writer.Write(Afloat);
                writer.Write(BoatX); writer.Write(BoatZ); writer.Write(Course); writer.Write(Speed);
                foreach(var island in archive)
                {
                    writer.Write(island!=null);
                    if(island==null) continue;
                    writer.Write(island.Work); writer.Write(island.PostUp);
                    writer.Write(island.PostX); writer.Write(island.PostZ);
                    // A record is immutable until docking discards it. Subsequent
                    // autosaves copy the existing blocks without rescanning beds.
                    if(island.Encoded!=null) { writer.Write(island.Encoded); continue; }
                    int start=(int)stream.Position;
                    // Pack runs of eight or more identical bytes (e.g. open
                    // water or cut swaths). FF is reserved as the run marker.
                    for(int j=0;j<island.Data.Length;)
                    {
                        byte b=island.Data[j]; int n=1;
                        while(n<255 && j+n<island.Data.Length && island.Data[j+n]==b) n++;
                        if(n>=8 || b==255) { writer.Write((byte)255); writer.Write((byte)n); writer.Write(b); }
                        else writer.Write(island.Data,j,n);
                        j+=n;
                    }
                    island.Encoded=WrittenBlock(stream,start);
                }
                WriteRun(writer);
                writer.Write(hash.ComputeHash(stream.GetBuffer(),0,(int)stream.Length));
                return Convert.ToBase64String(stream.GetBuffer(),0,(int)stream.Length);
            }
        }
        static int Pairs(int value) {
            int sums=(value&17)+((value>>2)&17);
            return (sums&3)+(sums>>4);
        }
        static byte[] WrittenBlock(MemoryStream stream,int start)
        {
            var block=new byte[(int)stream.Position-start];
            Buffer.BlockCopy(stream.GetBuffer(),start,block,0,block.Length);
            return block;
        }
        public static Voyage Load(string data)
        {
            if(string.IsNullOrEmpty(data) || data.Length>850000) return null;
            try
            {
                var bytes=Convert.FromBase64String(data);
                if(bytes.Length<100) return null;
                using(var hash=SHA256.Create())
                using(var r=new BinaryReader(new MemoryStream(bytes)))
                {
                    var digest=hash.ComputeHash(bytes,0,bytes.Length-32);
                    for(int i=0;i<32;i++) if(bytes[bytes.Length-32+i]!=digest[i]) return null;
                    int version=r.ReadInt32();
                    if(version<0x57494E35 || version>0x57494E39) return null;
                    int season=r.ReadInt32(), p=r.ReadInt32();
                    if((uint)p>=Stages || (uint)season>10000) return null;
                    var g=new Voyage(p,season);
                    g.Ticks=r.ReadInt64(); g.LifetimeSold=r.ReadInt32(); g.Turnovers=r.ReadInt32();
                    g.Cash=r.ReadInt32(); g.Lit=r.ReadBoolean();
                    for(int k=0;k<Tracks;k++) if((uint)(g.level[k]=r.ReadInt32())>20000) return null;
                    if(version>=0x57494E36)
                    {
                        g.Bagger=r.ReadByte(); g.AutoBag=r.ReadBoolean();
                        if(g.Bagger>2 || g.Bagger==0 && g.AutoBag) return null;
                    }
                    g.UpdateMotor();
                    g.X=r.ReadSingle(); g.Z=r.ReadSingle(); g.Heading=r.ReadSingle();
                    g.Gust=r.ReadSingle(); g.windCharge=r.ReadSingle(); g.Transit=r.ReadSingle();
                    if(!(g.Coast.Walkable(g.X,g.Z) &&
                        Math.Abs(g.Heading)<=360 && g.Time>=0 && g.Time<float.MaxValue &&
                        g.Gust>=0 && g.Gust<=11 && g.windCharge>=0 && g.windCharge<1 &&
                        g.Transit>=0 && g.Transit<=TransitMax && g.Cash>=0 && g.Turnovers>=0)) return null;
                    g.manifest=r.ReadInt32();
                    g.flightCapacity=version>=0x57494E37 ? r.ReadInt32() : g.manifest==0 ? 0 : g.Capacity;
                    if(version>=0x57494E37)
                    {
                        g.clean=r.ReadUInt64(); g.Finish=r.ReadByte();
                        if((g.clean>>Stages)!=0) return null;
                    }
                    if(version>=0x57494E38)
                    {
                        g.paid=r.ReadUInt64(); g.pennants=r.ReadUInt16();
                        if((g.pennants>>Route.Regions)!=0) return null; g.kits=r.ReadByte(); g.enabled=r.ReadByte();
                        g.GoalModule=r.ReadByte()-1;
                        if(g.GoalModule>=Tracks) return null;
                        if((g.paid>>Stages)!=0 || (g.kits>>KitGates.Length)!=0 || (g.enabled & ~g.kits)!=0) return null;
                    }
                    if((uint)g.manifest>g.Cells || (g.manifest==0)!=(g.flightCapacity==0) ||
                        g.flightCapacity<g.manifest || g.flightCapacity>2500000) return null;
                    g.work=r.ReadSingle(); g.Special=r.ReadBoolean(); g.PostUp=r.ReadBoolean();
                    g.PostX=r.ReadSingle(); g.PostZ=r.ReadSingle(); g.RoverX=r.ReadSingle(); g.RoverZ=r.ReadSingle();
                    g.stroke=r.ReadSingle(); g.vacuum=r.ReadSingle(); g.bee=r.ReadSingle(); g.rover=r.ReadSingle(); g.active=r.ReadSingle();
                    if(!(g.work>=0 && g.work<=Reservoir)) return null;
                    for(int i=0;i<g.Cells;i++)
                    {
                        Bed b=g.field[i]=(Bed)r.ReadByte();
                        if(!g.Planted(i) && b!=Bed.Growing) return null;
                        if((byte)b==4) {g.split[i]=true; g.field[i]=Bed.Growing; continue;}
                        if(b>Bed.Delivered) return null;
                        if(b==Bed.Loose) g.Loose++;
                        if(b==Bed.Packed)
                        {
                            if(g.Bag==g.Capacity) return null;
                            if(g.Coast.Plot[i]) g.OrderPacked++;
                            g.cargo[g.Packed++]=i; g.PackedValue+=g.Value(i);
                        }
                        if(b==Bed.Delivered) { g.Sold++; if(g.Coast.Plot[i]) g.OrderSold++; }
                        if(g.Variety>0 && g.breed[i]==g.Variety) {
                            if(b==Bed.Delivered) g.SpecialtySold++;
                            if(b==Bed.Packed) g.SpecialtyBag++;
                        }
                    }
                    var packed=new bool[g.Cells];
                    for(int i=0;i<g.Packed;i++)
                    {
                        int id=r.ReadUInt16();
                        if(id>=g.Cells || packed[id] || g.field[id]!=Bed.Packed) return null;
                        packed[id]=true; g.cargo[i]=id;
                        if(i>=g.manifest) g.bagTokens+=g.Value(id);
                    }
                    if(g.manifest>g.Packed || (g.manifest>0)!=(g.Transit>0)) return null;
                    g.signals=r.ReadUInt64(); g.Destination=r.ReadInt32(); g.Afloat=r.ReadBoolean();
                    g.BoatX=r.ReadSingle(); g.BoatZ=r.ReadSingle(); g.Course=r.ReadSingle(); g.Speed=r.ReadSingle();
                    if(g.Season==0 && g.Bagger!=0 && g.Lights<(g.Bagger==1 ? LinkLights : CompactorLights)) return null;
                    if((g.signals>>Stages)!=0 || g.Powered(p)!=g.Lit || (uint)g.Destination>=Stages ||
                        g.Afloat && (!g.NearDock || g.Packed!=0 || !Navigable(g.BoatX,g.BoatZ) ||
                        !(Math.Abs(g.Speed)<=30 && g.Course>=0 && g.Course<=360))) return null;
                    long prior=0;
                    for(int i=0;i<Stages;i++)
                    {
                        prior+=(long)g.Season*Route.Goal(i);
                        if(!r.ReadBoolean()) {
                            if(i!=p && g.Powered(i)) return null;
                            continue;
                        }
                        if(i==p) return null;
                        var v=new Record{Work=r.ReadSingle(),PostUp=r.ReadBoolean(),PostX=r.ReadSingle(),PostZ=r.ReadSingle()};
                        if(!(v.Work>=0 && v.Work<=Reservoir)) return null;
                        var coast=Coastline.At(i);
                        int cells=coast.Soil.Length;
                        v.Data=new byte[(cells+3)/4];
                        for(int j=0;j<v.Data.Length;)
                        {
                            byte b=r.ReadByte();
                            if(b!=255) { v.Data[j++]=b; continue; }
                            int n=r.ReadByte(); b=r.ReadByte();
                            if(n==0 || n>v.Data.Length-j) return null;
                            while(n-->0) v.Data[j++]=b;
                        }
                        int sold=0;
                        for(int j=0;j<v.Data.Length;j++) {
                            int states=v.Data[j];
                            if(states==0) continue;
                            // OR checks occupancy, AND selects only 11 (sold).
                            int occupied=(states | (states>>1))&85;
                            if((occupied & ~coast.SoilPairs[j])!=0) return null;
                            int delivered=(states & (states>>1))&85;
                            sold+=Pairs(delivered);
                            v.Order+=Pairs(delivered & coast.PlotPairs[j]);
                        }
                        if(g.Powered(i) && sold<Route.Goal(i)) return null;
                        v.Sold=sold;
                        prior+=sold; g.archive[i]=v;
                    }
                    for(int i=0;i<Stages;i++)
                    {
                        if(g.Paid(i) && g.OrderAt(i)<Target(i)) return null;
                        if(g.PressedAt(i)==Coastline.At(i).Beds) g.clean|=1UL<<i;
                        else if(g.Season==0 && g.CleanSweep(i)) return null;
                    }
                    for(int i=0;i<Route.Regions;i++) {
                        if(g.DistrictPaid(i)==Route.Legs) g.pennants|=1<<i;
                        else if(g.Season==0 && g.Pennant(i)) return null;
                    }
                    for(int k=0;k<KitGates.Length;k++) if(g.Fitted((Kit)k) && !g.Available((Kit)k)) return null;
                    if(!g.ReadRun(r,version<0x57494E39) || !g.Paint(g.Finish)) return null;
                    foreach(int pin in g.Pins) if(g.field[pin]>=Bed.Packed) g.Contacts++;
                    if(r.BaseStream.Position!=bytes.Length-32 || (g.Lit && !g.Ready) ||
                       g.LifetimeSold<prior+g.Sold || g.Turnovers>g.LifetimeSold ||
                       g.Cash>g.LifetimeSold*62L || (g.Transit>0 && (g.Packed==0 || g.level[3]<2))) return null;
                    return g;
                }
            }
            catch(FormatException) { return null; }
            catch(IOException) { return null; }
        }
    }
}
