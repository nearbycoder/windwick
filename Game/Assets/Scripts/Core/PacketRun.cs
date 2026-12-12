using System;
using System.IO;

namespace Windwick
{
    // Each pier has one outbound consignment per season. Only a real docking
    // can stamp the waybill, even when course assist does the steering.
    public sealed partial class Voyage
    {
        public static readonly string[] Freight={
            "Mill flour","Net floats","Whitewash","Apple crates","Milk churns","Seed envelopes",
            "Fern trays","Orchid cuttings","Dry palm fibre","Glass panes","Saplings","Plum grafts",
            "Plum jam","Wick oil","Reed baskets","Tea chests","Fish feed","Bell rope",
            "Survey stakes","Chart paper","Sight glass","Brass dividers","Buoy chain","Sounding charts",
            "Anchor pins","Lifting slings","Caulking cotton","Test coils","Copper seals","Grit sacks",
            "Snow goggles","Ice markers","Wool blankets","Stove bricks","Meltwater flasks","Pump bearings",
            "Pipe clamps","Water filters","Clay jugs","Saffron tins","Well covers","Drinking water",
            "Fire clay","Glass samples","Chalk blocks","Casting sand","Insulators","Cable joints",
            "Passenger lists","Rose baskets","Pilot charts","Model ferry","Crew letters","Keeper's mail"};
        public static readonly string[] CargoNotes={
            "Mara has been using the mill to sort relief supplies. Every boat that leaves with a load saves the tug a trip.",
            "The growers packed the roots in wet cloth. Please keep the crate upright until the nursery hands can take it.",
            "The bell crews are trading stores across the bay. Look for the keeper with a coil of red rope.",
            "The pilots are redrawing the reef charts by hand. The blue mark on this case means it goes to the survey boat.",
            "The shipyard crane is down. The crew split the repair load into boxes a single deckhand can lift.",
            "The mountain train stops short of the water. A porter will meet you where the plank walk meets the pier.",
            "The pump crew has a handcart waiting. They're passing supplies along the old cistern road.",
            "The yard stamped this case with a little lighthouse. The repair tug's engineer will sign for it.",
            "The passenger office is clearing the backlog. Even the keeper's letters have a ferry ticket home."};
        public int Parcel {get; private set;}=-1;
        public int Recipient => Parcel<0 ? -1 : SendTo(Parcel);
        public static int SendTo(int p) => (p+1)%Stages;
        public static int Shipping(int p) => 85+(p/6+1)*(p%6==5 ? 410 : 180);
        ulong shipped;
        static int PopCount(ulong bits) {
            int n=0;
            for(;bits!=0;bits&=bits-1) n++;
            return n;
        }
        public int Shipments => PopCount(shipped);
        public bool Shipped(int p) => (shipped & (1UL<<p))!=0;
        public bool CanLoad => !Afloat && Parcel<0 && Lit && !Shipped(Port);
        public bool TakeCase()
        {
            if(!CanLoad) return false;
            Parcel=Port;
            MarkPort(Recipient);
            return true;
        }
        public bool ReturnCase()
        {
            if(Afloat || Port!=Parcel) return false;
            Parcel=-1;
            return true;
        }
        void SignForCargo()
        {
            if(Port!=Recipient) return;
            Cash+=Shipping(Parcel);
            shipped|=1UL<<Parcel;
            Parcel=-1;
        }

        // Three punches make a ticket. Locations follow the soil mask rather
        // than a second random stream, so old meadows can give credit too.
        readonly ulong[] punches=new ulong[3];
        public bool Found(int p,int j) => (punches[j]&(1UL<<p))!=0;
        public int Stubs(int p) => (Found(p,0)?1:0)+(Found(p,1)?1:0)+(Found(p,2)?1:0);
        public int Tickets => PopCount(punches[0]&punches[1]&punches[2]);
        public int DistrictTickets(int r) => PopCount(((punches[0]&punches[1]&punches[2])>>(6*r))&63);
        public int NextStub()
        {
            int best=-1;
            float d=float.MaxValue;
            for(int j=0;j<3;j++) {
                if(Found(Port,j)) continue;
                int id=Coast.Stubs[j];
                float dist=Distance(BedX(id),BedZ(id));
                if(dist<d) { best=id; d=dist; }
            }
            return best;
        }
        void Recover(int cell)
        {
            var sites=Coast.Stubs;
            for(int j=0;j<3;j++) if(cell==sites[j] && !Found(Port,j)) {
                punches[j]|=1UL<<Port;
                int n=Stubs(Port);
                int paint=n==3 ? Array.IndexOf(TicketGoals,Tickets) : -1;
                Notice?.Invoke(paint>0 ? HullNames[paint]+" hull paint unlocked    ·    Logbook" :
                    n==3 ? Title+" ticket complete" : $"Ferry ticket    ·    {n} of 3 pieces recovered");
            }
        }
        public static readonly string[] HullNames={"Tangerine","Atlantic","Wine red","Jade","Buttercup","Lilac","Pearl","Midnight"};
        public static readonly int[] TicketGoals={0,1,3,6,12,24,36,54};
        public int Hull {get; private set;}
        public bool PaintBoat(int n) {
            if((uint)n>=HullNames.Length || Tickets<TicketGoals[n]) return false;
            Hull=n;
            return true;
        }

        public long SeaTicks {get; private set;}
        public long SeasonTicks => Ticks-startTick;
        public long FinishTicks {get; private set;}
        public long BestTicks {get; private set;}
        public double Metres {get; private set;}
        long startTick;
        bool partialClock;
        public bool CompleteClock => !partialClock;
        void CheckFinish() {
            if(!Won || partialClock) return;
            FinishTicks=SeasonTicks;
            if(BestTicks==0 || FinishTicks<BestTicks) BestTicks=FinishTicks;
        }
        void ResetRun() {
            startTick=Ticks; SeaTicks=FinishTicks=0; Metres=0; partialClock=false;
            Parcel=-1; shipped=0;
        }
        // Repeated bytes are common along parallel passes. Each 1-byte
        // control stores either 1..128 literal bytes or 1..128 equal bytes.
        static void WriteStripe(BinaryWriter w,byte[] data)
        {
            int literal=0;
            for(int i=0;i<data.Length;) {
                int n=1;
                while(i+n<data.Length && data[i+n]==data[i] && n<128) n++;
                if(n>=3 || i-literal==128) {
                    if(i>literal) {
                        w.Write((byte)(i-literal-1));
                        w.Write(data,literal,i-literal);
                    }
                    if(n>=3) {
                        w.Write((byte)(127+n)); w.Write(data[i]); i+=n;
                    }
                    literal=i;
                } else i++;
            }
            if(literal<data.Length) {
                w.Write((byte)(data.Length-literal-1));
                w.Write(data,literal,data.Length-literal);
            }
        }
        static bool ReadStripe(BinaryReader r,byte[] data)
        {
            int i=0;
            while(i<data.Length) {
                int header=r.ReadByte();
                int count=(header&127)+1;
                if(count>data.Length-i) return false;
                if(header<128) {
                    if(r.Read(data,i,count)!=count) return false;
                    i+=count;
                } else {
                    byte value=r.ReadByte();
                    while(count-->0) data[i++]=value;
                }
            }
            return true;
        }
        void WriteRun(BinaryWriter w) {
            w.Write(shipped); w.Write((byte)(Parcel+1));
            foreach(ulong b in punches) w.Write(b);
            w.Write((byte)Hull);
            w.Write(startTick); w.Write(SeaTicks); w.Write(FinishTicks); w.Write(BestTicks);
            w.Write(Metres); w.Write(partialClock);
            w.Write(WingLeft); w.Write((byte)DispatchAt);
            w.Write((byte)(GoalKit+1));
            WriteStripe(w,nap);
            foreach(var saved in archive) if(saved!=null) {
                if(saved.Stripes!=null) { w.Write(saved.Stripes); continue; }
                int start=(int)w.BaseStream.Position;
                WriteStripe(w,saved.Nap);
                saved.Stripes=WrittenBlock((MemoryStream)w.BaseStream,start);
            }
        }
        bool ReadRun(BinaryReader r,bool legacy)
        {
            if(legacy) {
                partialClock=Ticks>0; startTick=Ticks;
            } else {
                shipped=r.ReadUInt64(); Parcel=r.ReadByte()-1;
                for(int j=0;j<3;j++) punches[j]=r.ReadUInt64();
                Hull=r.ReadByte();
                startTick=r.ReadInt64(); SeaTicks=r.ReadInt64(); FinishTicks=r.ReadInt64(); BestTicks=r.ReadInt64();
                Metres=r.ReadDouble(); partialClock=r.ReadBoolean();
                if((shipped & ~signals)!=0 || Parcel>=Stages || Parcel>=0 &&
                    (!Powered(Parcel) || Shipped(Parcel) || Recipient==Port)) return false;
                foreach(ulong bits in punches) if((bits>>Stages)!=0) return false;
                if(startTick<0 || startTick>Ticks || SeaTicks<0 || SeaTicks>SeasonTicks ||
                    FinishTicks<0 || FinishTicks>SeasonTicks || BestTicks<0 || BestTicks>Ticks ||
                    (FinishTicks>0)!=(Won && !partialClock) || !(Metres>=0 && Metres<=SeaTicks*.61)) return false;
            }
            if(!legacy) {
                WingLeft=r.ReadBoolean(); DispatchAt=r.ReadByte();
                if(WingLeft && !Fitted(Kit.Wing) || DispatchAt!=100 && (!Fitted(Kit.Dispatch) ||
                    DispatchAt!=50 && DispatchAt!=75 && DispatchAt!=90)) return false;
                GoalKit=r.ReadByte()-1;
                if(GoalKit>=KitGates.Length || GoalKit>=0 && (GoalModule>=0 || Fitted((Kit)GoalKit))) return false;
                if(!ReadStripe(r,nap)) return false;
            }
            foreach(var record in archive) {
                if(record==null) continue;
                int n=(record.Data.Length+1)/2;
                record.Nap=new byte[n];
                if(!legacy && !ReadStripe(r,record.Nap)) return false;
            }
            for(int p=0;p<Stages;p++) for(int j=0;j<3;j++) {
                int id=Coastline.At(p).Stubs[j];
                var a=archive[p];
                bool picked=p==Port ? field[id]>=Bed.Packed : a!=null && ((a.Data[id/4]>>(id%4*2))&3)==3;
                if(legacy && picked) punches[j]|=1UL<<p;
                if(picked && !Found(p,j) || Season==0 && Found(p,j)!=picked) return false;
            }
            return PaintBoat(Hull);
        }
    }
}
