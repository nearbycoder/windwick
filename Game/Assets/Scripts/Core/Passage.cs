using System;

namespace Windwick
{
    public sealed partial class Voyage
    {
        ulong signals, clean;
        public int PressedAt(int p) => p==Port ? Sold : archive[p]?.Sold ?? 0;
        public bool CleanSweep(int p) => (clean & (1UL<<p))!=0;
        public int Sweeps {
            get { int n=0; for(ulong b=clean;b!=0;b&=b-1)n++; return n; }
        }
        public int Finish {get; private set;}
        public static readonly string[] Finishes={"Harbor teal","Vermilion","Indigo","Olive","Aubergine","Copper","Porcelain","Sunrise gold"};
        public static readonly int[] SweepGoals={0,1,2,4,8,16,27,54};
        public bool Paint(int finish)
        {
            if((uint)finish>=Finishes.Length || Sweeps<SweepGoals[finish]) return false;
            Finish=finish;
            return true;
        }
        public bool Powered(int island) => (signals & (1UL<<island))!=0;
        public int Lights
        {
            get { int n=0; for(ulong b=signals;b!=0;b&=b-1)n++; return n; }
        }
        public int NextPort
        {
            get {
                for(int i=1;i<=Stages;i++) if(!Powered((Port+i)%Stages)) return (Port+i)%Stages;
                return Port;
            }
        }
        public bool Afloat {get; private set;}
        public bool NearDock => Math.Abs(X)<1.5f && Z<-8;
        public float BoatX {get; private set;}
        public float BoatZ {get; private set;}
        public float Course {get; private set;}
        public float Speed {get; private set;}
        public float TopSpeed => 17+13*Rise(level[5],12);
        public int Destination {get; private set;}=1;
        public int Dock
        {
            get {
                if(!Afloat) return -1;
                foreach(int i in SeaIndex.Nearby(BoatX,BoatZ))
                {
                    var c=Coastline.At(i);
                    float x=BoatX-c.CX,z=BoatZ-c.DockZ;
                    if(x*x+z*z<8*8) return i;
                }
                return -1;
            }
        }
        public int NearestUnlit()
        {
            float x=Afloat ? BoatX : Coast.CX,z=Afloat ? BoatZ : Coast.DockZ;
            int nearest=-1;
            float best=float.MaxValue;
            for(int p=0;p<Stages;p++) {
                if(Powered(p) || p==Port && !Afloat && Lights<Stages-1) continue;
                var c=Coastline.At(p);
                float dx=x-c.CX,dz=z-c.DockZ;
                float d=dx*dx+dz*dz;
                if(d<best) { best=d; nearest=p; }
            }
            return nearest;
        }
        public void CycleDestination()
        {
            for(int step=1;step<=Stages;step++)
            {
                int p=(Destination+step)%Stages;
                if(!Powered(p) && (p!=Port || Afloat || Lights==Stages-1)) { Destination=p; return; }
            }
        }
        public void MarkPort(int p) { if((uint)p<Stages) Destination=p; }
        public bool Board()
        {
            if(Afloat || !NearDock) return false;
            if(manifest>0) Unload(true);
            if(Bag>0) Unload(false);
            if(Destination==Port) Destination=NextPort;
            BoatX=Coast.CX; BoatZ=Coast.DockZ;
            Speed=0; Course=180; Afloat=true;
            return true;
        }
        public bool Disembark()
        {
            int p=Dock;
            if(p<0) return false;
            Speed=0; Afloat=false;
            if(p!=Port)
            {
                StoreIsland();
                Land(p);
                RecallIsland();
            }
            SignForCargo();
            X=0; Z=-9; Heading=0;
            if(Destination==Port) Destination=Parcel>=0 ? Recipient : NextPort;
            return true;
        }
        public bool NewSeason()
        {
            if(!Won || Afloat) return false;
            ResetRun();
            Season++; paid=signals=0; Destination=1;
            Array.Clear(archive,0,Stages); Land(0);
            return true;
        }
        // A 32 m bucket includes every coast whose existing 80 m test
        // can intersect it. The exact shoreline and pier checks are unchanged.
        static class SeaIndex
        {
            const int Across=48,High=36;
            static readonly int[][] bins=Build();
            static int[][] Build() {
                var result=new int[Across*High][];
                var ids=new int[Stages];
                for(int i=0;i<result.Length;i++) {
                    int count=0;
                    float x=(i%Across)*32-140+16,z=(i/Across)*32-150+16;
                    for(int j=0;j<Stages;j++) {
                        var c=Coastline.At(j);
                        if(Math.Abs(x-c.CX)<=96 && Math.Abs(z-c.CZ)<=96) ids[count++]=j;
                    }
                    var bin=result[i]=new int[count];
                    Array.Copy(ids,bin,count);
                }
                return result;
            }
            public static int[] Nearby(float x,float z) => bins[((int)(z+150)>>5)*Across+((int)(x+140)>>5)];
        }
        public static bool Navigable(float x,float z,float pad=0)
        {
            if(!(x>=-140 && x<=1370 && z>=-150 && z<=1000)) return false;
            foreach(int i in SeaIndex.Nearby(x,z))
            {
                var c=Coastline.At(i);
                float dx=x-c.CX,dz=z-c.CZ;
                if(Math.Abs(dx)>80 || Math.Abs(dz)>80) continue;
                if(c.Edge(dx,dz)<4.65f+pad || Math.Abs(dx)<2.7f+pad && z>c.DockZ+1.65f-pad && dz<0) return false;
            }
            return true;
        }
        public void Helm(float rudder,float thrust,bool fast,bool brake=false)
        {
            if(!Afloat || !(Math.Abs(rudder)<=1 && Math.Abs(thrust)<=1)) return;
            Ticks++; SeaTicks++;
            float oldX=BoatX,oldZ=BoatZ;
            Course=(Course+rudder*Tick*(116-38*Math.Abs(Speed)/TopSpeed)+360)%360;
            float wanted=brake ? 0 : thrust*(thrust<0 ? 8 : fast ? TopSpeed : TopSpeed*.67f);
            float delta=Tick*(brake ? 48 : thrust==0 || wanted*Speed<0 ? 17 : 10);
            if(On(Kit.Propeller)) delta*=1.65f;
            Speed+=Math.Max(-delta,Math.Min(delta,wanted-Speed));
            float x=BoatX+Speed*Tick*(float)Math.Sin(Course*Math.PI/180);
            float z=BoatZ+Speed*Tick*(float)Math.Cos(Course*Math.PI/180);
            if(Navigable(x,z)) { BoatX=x; BoatZ=z; }
            else if(Navigable(x,BoatZ)) { BoatX=x; Speed*=.95f; }
            else if(Navigable(BoatX,z)) { BoatZ=z; Speed*=.95f; }
            else Speed=0;
            double dx=BoatX-oldX,dz=BoatZ-oldZ;
            Metres+=Math.Sqrt(dx*dx+dz*dz);
        }

        // Only the active island needs a full simulation. A moored field has
        // no cargo in transit, so its three states and split stems fit in 2 bits.
        sealed class Record
        {
            public byte[] Data, Nap, Encoded, Stripes;
            public int Sold, Order;
            public float Work,PostX,PostZ;
            public bool PostUp;
        }
        readonly Record[] archive=new Record[Stages];
        public bool Visited(int p) => p==Port || archive[p]!=null;
        void StoreIsland()
        {
            var bytes=new byte[(Cells+3)/4];
            for(int i=0;i<Cells;i++)
                bytes[i/4]|=(byte)((split[i] ? 2 : (int)field[i])<<((i%4)*2));
            archive[Port]=new Record{Data=bytes,Nap=nap,Sold=Sold,Order=OrderSold,Work=work,PostUp=PostUp,PostX=PostX,PostZ=PostZ};
        }
        void RecallIsland()
        {
            Record r=archive[Port];
            if(r==null) return;
            nap=r.Nap; work=r.Work; PostUp=r.PostUp && level[5]>=2; PostX=r.PostX; PostZ=r.PostZ;
            for(int i=0;i<Cells;i++)
            {
                var b=(Bed)((r.Data[i/4]>>((i%4)*2))&3);
                if(b==Bed.Packed) { split[i]=true; continue; }
                field[i]=b;
                if(b==Bed.Loose) Loose++;
                if(b==Bed.Delivered)
                {
                    Sold++;
                    if(Coast.Plot[i]) OrderSold++;
                    if(Variety>0 && breed[i]==Variety) SpecialtySold++;
                }
            }
            foreach(int pin in Pins) if(field[pin]==Bed.Delivered) Contacts++;
            Lit=Powered(Port);
            archive[Port]=null;
        }
    }
}
