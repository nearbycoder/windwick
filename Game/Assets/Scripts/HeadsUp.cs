using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        Texture2D vignette,edge;
        Texture2D ring;
        int gaugeStep=-1;
        readonly Color32[] dialPixels=new Color32[96*96];
        readonly byte[] sector=new byte[96*96];
        readonly Color32[,] dialShades=new Color32[3,96*96];
        bool quiet;
        static readonly Color White=RGB("fffdf2"), Soft=RGB("cde9e6"), Night=RGB("092832");
        static readonly Color Hair=Alpha(Soft,.16f);
        static readonly Color Backing=Alpha(Night,.62f);
        static readonly Color Accent=RGB("91f6d6");

        // Three low-resolution feathered shadows leave the view between them clear.
        void PrepareOverlay()
        {
            vignette=new Texture2D(96,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            edge=new Texture2D(96,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<96;i++)
            for(int j=0;j<64;j++)
            {
                float a=i/95f,b=j/63f;
                float corner=Mathf.Sqrt(a*a+b*b);
                vignette.SetPixel(i,j,Alpha(Night,.82f*(1-Mathf.SmoothStep(0,1,corner))));
                float radial=Mathf.Sqrt(Mathf.Pow(2*a-1,2)+Mathf.Pow(2*b-1,2));
                edge.SetPixel(i,j,Alpha(Night,.72f*(1-Mathf.SmoothStep(0,1,radial))));
            }
            vignette.Apply(false,true); edge.Apply(false,true);
            PrepareDial();
        }
        void PrepareDial()
        {
            ring=new Texture2D(96,96,TextureFormat.RGBA32,false);
            for(int i=0;i<96;i++)
            for(int j=0;j<96;j++)
            {
                float x=i-47.5f,y=j-47.5f;
                float a=Mathf.Repeat(Mathf.Atan2(x,y)/(Mathf.PI*2),1);
                float r=Mathf.Sqrt(x*x+y*y);
                float stroke=Mathf.Clamp01(3.3f-Mathf.Abs(42-r));
                int id=j*96+i;
                sector[id]=(byte)(50*a);
                for(int k=0;k<3;k++) {
                    var c=Color.Lerp(Alpha(Night,.50f),k==0 ? Alpha(White,.34f) : k==1 ? Accent : Gold,stroke);
                    c.a*=Mathf.Clamp01(46-r);
                    dialShades[k,id]=c;
                }
            }
        }
        Texture2D Gauge(int amount)
        {
            if(amount==gaugeStep) return ring;
            int tint=amount==50 ? 2 : 1;
            for(int i=0;i<dialPixels.Length;i++)
                dialPixels[i]=dialShades[sector[i]<amount ? tint : 0,i];
            ring.SetPixelData(dialPixels,0);
            ring.Apply(false,false);
            gaugeStep=amount;
            return ring;
        }
        void FloatText(float x,float y,float w,float h,string s,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            Text(x,y+1.55f,w,h,s,size,Alpha(Deep,.75f),true,align);
            Text(x,y,w,h,s,size,color,true,align);
        }
        void EdgeFade(float x,float y,float w,float h,bool flipX=false,bool flipY=true)
        {
            GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),vignette,new Rect(flipX?1:0,flipY?1:0,flipX?-1:1,flipY?-1:1));
        }
        void Shortcut(float left,float top,string key,string action,float keyWidth)
        {
            Box(left,top+2,keyWidth,21,Alpha(White,.23f),6);
            Mid(left,top+1,keyWidth,22,key,13,White);
            FloatText(left+keyWidth+6,top,62,25,action,15,White);
        }

        void Hud()
        {
            float mid=W*.5f;
            if(quiet && !useTouch) return;

            EdgeFade(-8,-4,476,game.Quota>0 ? 343 : 306);
            FloatText(28,14,221,33,game.Title,23,White);
            string progress=$"{game.Lights:00}  /  {Voyage.Stages}";
            FloatText(215,18,62,28,progress,14,Accent,TextAnchor.MiddleRight);
            Progress(29,53,248,5,(float)game.Sold/game.Goal,Gold);
            FloatText(29,63,197,25,$"Lamp fuel   {game.Sold:N0} / {game.Goal:N0}",15,White);
            for(int i=0;i<game.Pins.Length;i++)
            {
                float left=283-(game.Pins.Length-i)*18;
                bool found=game.State(game.Pins[i])>=Bed.Packed;
                Box(left-1,69,13,13,Alpha(Ink,.65f),7);
                Box(left,70,11,11,found ? Accent : Alpha(White,.8f),6);
                if(!found) Box(left+2,72,7,7,Ink,4);
            }
            if(game.Quota>0) FloatText(29,88,282,25,$"{(game.Variety==1?"Local seed":"Gold grass")}   {game.SpecialtySold:N0} / {game.Quota:N0}",15,Accent);

            EdgeFade(W-633,-4,644,216,true);
            string tokens=game.Cash.ToString("N0");
            float tw=Mathf.Max(23,tokens.Length*13.6f);
            Image(mark,W-tw-65,17,31);
            FloatText(W-tw-32,14,tw+4,37,tokens,23,Gold,TextAnchor.MiddleRight);
            if(!useTouch)
            {
                Shortcut(W-493,54,"I","Log",22);
                Shortcut(W-411,54,"J","Orders",24);
                if(game.CanClaim(game.Port)) Box(W-422,63,7,7,Gold,4);
                Shortcut(W-298,54,"C","View",24);
                Shortcut(W-207,54,"Tab","Shop",36);
                Shortcut(W-110,54,"M","Map",24);
                if(!game.Equipped && game.Cash>=game.Price((Module)game.Shortfall))
                    Box(W-217,64,6,6,Gold,3);
            }
            float bagY=game.Quota>0 ? 125 : 94;

            float f=(float)game.Bag/game.Capacity;
            Image(Gauge(Voyage.GaugeStep(game.Bag,game.Capacity)),25,bagY,55);
            Image(badges[1],36,bagY+10,33);
            FloatText(89,bagY+1,211,29,$"{game.Bag:N0} / {game.Capacity:N0}",19,f>=1 ? Gold : White);
            string device=game.Special && (!pull || trim) ? Route.Specialty[game.Region] : game.Item(pull&&!trim ? Module.Fan : Module.Head);
            FloatText(90,bagY+26,222,23,game.Transit>0 ? $"Bumble   {game.InFlight:N0}   ·   {game.Transit:0.0}s" : game.AutoBag ? "Auto-bag on" : device,15,Soft);
            if(game.Bag>0) {
                Image(mark,90,bagY+54,18);
                FloatText(114,bagY+49,285,26,$"{game.BagWorth:N0}"+(f>=1 ? "   incl. bonus" : f>=.9f ? $"   ·   {game.Capacity-game.Bag:N0} to bonus" : " on board"),15,Gold);
            }
            if(pace || tapTools) FloatText(W-290,useTouch ? 115:82,260,25,(pace ? "Row pace" : "")+
                (pace && tapTools ? "    ·    " : "")+(tapTools ? (trim && pull ? "Mow + collect" : trim ? "Mowing" : pull ? "Collecting" : "Tap tools") : ""),15,Accent,TextAnchor.MiddleRight);
            if(readout || lineLock || turn!=null || drive!=null) {
                float line=useTouch ? 151 : 114;
                if(lineLock || turn!=null || drive!=null) {
                    FloatText(W-283,line,252,27,drive!=null ? $"Row    {drive.Distance(game):0.0} m    /    {drive.Cuttings(game):N0} cut" : turn!=null ? "Turning to the next row" : $"Locked   ·   {Mathf.Repeat(yaw,360):000}°",16,Accent,TextAnchor.MiddleRight);
                    line+=29;
                }
                if(readout) {
                    Box(W-233,line,205,58,Backing,15);
                    Mid(W-228,line+2,195,29,$"{catchRate:0.0} cuts/s    ·    Deck {game.WorkFraction:0%}",15,White);
                    Progress(W-215,line+37,169,6,game.WorkFraction,game.WorkFraction<.3f ? Gold : Mint);
                }
            }
            if(game.SavingsTarget>0) {
                int cost=game.SavingsTarget;
                int expected=game.Cash+game.FlightWorth+game.BagWorth;
                bool gated=game.GoalKit>=0 && !game.Available((Voyage.Kit)game.GoalKit);
                bool funded=cost<=game.Cash;
                float y=bagY+(search==Search.Order || game.CanClaim(game.Port) ? 125 : 84);
                Box(26,y,258,51,Backing,13);
                string status=funded ? gated ? $"{Voyage.KitGates[game.GoalKit]} lights" : "Ready to fit" :
                    expected>=cost ? "Sell load" : $"{cost-game.Cash:N0} to go";
                FloatText(39,y+1,231,30,game.SavingsName+"   ·   "+status,15,funded ? Gold : White);
                Progress(39,y+34,230,5,(float)expected/cost,Alpha(Gold,.76f));
                Box(39,y+34,230*Mathf.Min(1,(float)game.Cash/cost),5,funded ? Gold : Accent,3);
            }
            if(search==Search.Order || game.CanClaim(game.Port)) {
                bool claim=game.CanClaim(game.Port);
                float y=bagY+83;
                Box(26,y,258,35,Backing,14);
                FloatText(38,y,234,34,claim ? (useTouch ? "Orders" : "J   Orders")+$"   ·   Claim {Voyage.Fee(game.Port):N0}" :
                    $"Order    {game.OrderSold:N0} / {Voyage.Target(game.Port):N0}    +{game.OrderPacked:N0}",16,claim ? Gold : Coral);
            }
            if(game.Gust>0)
            {
                GUI.DrawTexture(new Rect(mid-108,-41,216,120),edge);
                FloatText(mid-76,10,152,24,"TAILWIND",14,Accent,TextAnchor.MiddleCenter);
                Progress(mid-50,38,100,3,game.Gust/(6+5*game.Level(Module.Dynamo)/(22f+game.Level(Module.Dynamo))),Accent);
            }
            string help=Hint();
            if(help.Length>0)
            {
                float width=Mathf.Clamp(help.Length*10.4f+112,328,678);
                Box(mid-width*.5f+29,H-59,width-58,37,Alpha(Night,.77f),18);
                FloatText(mid-width*.5f,H-58,width,34,help,16,White,TextAnchor.MiddleCenter);
            }
            if(noticeTime>0)
            {
                float yy=61+Mathf.Max(0,toastFlash)*25;
                float width=Mathf.Clamp(notice.Length*11+68,236,550);
                float alpha=Mathf.Clamp01(noticeTime*3);
                GUI.color=Alpha(Color.white,alpha);
                GUI.DrawTexture(new Rect(mid-width*.5f,yy-20,width,76),edge);
                FloatText(mid-width*.5f,yy,width,35,notice,17,Gold,TextAnchor.MiddleCenter);
                GUI.color=Color.white;
            }
            bool pressCloser=game.PostUp && game.Distance(game.PostX,game.PostZ)<game.Distance(Voyage.PressX,Voyage.PressZ);
            void PressMarker() {
                if(pressCloser) Waypoint(new Vector3(game.PostX,1.5f,game.PostZ),"Post",Gold);
                else Waypoint(new Vector3(Voyage.PressX,2.68f,Voyage.PressZ),"Press",Gold);
            }
            if(placed) Waypoint(marker+Vector3.up*1.7f,"Pin",Coral);
            else if(focusBed>=0 && game.Bag<game.Capacity) {
                string job=search==Search.Ticket ? "Ticket" : game.State(focusBed)==Bed.Loose ? "Collect" : search==Search.Order ? "Order" : System.Array.IndexOf(game.Pins,focusBed)>=0 ? "Contact" :
                    game.NeedsType ? "Crop" : "Mow";
                Waypoint(new Vector3(game.BedX(focusBed),search==Search.Ticket ? 1.83f : 1.32f,game.BedZ(focusBed)),job,search==Search.Ticket ? Lilac : search==Search.Order ? Coral : Accent);
            }
            else if(game.Bag==game.Capacity && game.Level(Module.Bee)<2 && !game.NearPress)
                PressMarker();
            else if(game.Lit && !game.NearDock) Waypoint(new Vector3(0,1.9f,Coastline.Pier),"Boat",Gold);
            else if(!game.Lit && game.Ready && !game.NearLight) Waypoint(new Vector3(0,3.14f,game.LampZ),"Relay",Mint);
            else if(!game.Ready && !game.NearPress && game.Bag>0 && game.Level(Module.Bee)<2 &&
                (f>.68f || game.Sold==0 && game.Bag>=32 || game.Sold+game.Packed>=game.Goal))
                PressMarker();
            else if(game.Contacts<game.Pins.Length && game.Cut>game.Goal*.7f)
            {
                int nearest=-1; float dist=999;
                foreach(int pin in game.Pins)
                {
                    float d=game.Distance(game.BedX(pin),game.BedZ(pin));
                    if(game.State(pin)>=Bed.Packed || d>=dist) continue;
                    nearest=pin; dist=d;
                }
                if(nearest>=0) Waypoint(new Vector3(game.BedX(nearest),1.85f,game.BedZ(nearest)),"Contact",Mint);
            }
            if(useTouch) TouchHud();
        }
        string Hint()
        {
            if(drive!=null) return useTouch ? "Move or stop mowing to end the row" : "X   End row    ·    Steer or release Mow to stop";
            if(game.AtOrders) return useTouch ? "Orders   ·   Check the harbor board" : "E   Read harbor orders";
            if(game.NearDock) {
                if(game.CanLoad) return useTouch ? "Log    ·    Freight available" : "E    Board motorboat     ·     I    Freight available";
                if(game.Parcel>=0) return (useTouch ? "Board" : "E   Board")+"    ·    Deliver to "+Route.Ports[game.Recipient];
                return useTouch ? "Tap Board to set sail" : "E    Board motorboat     ·     M    Map";
            }
            if(focusBed>=0 && game.Bag<game.Capacity) return "";
            if(game.Bag>=game.Capacity && game.Level(Module.Bee)<2) return "Catcher full    ·    Walk to the press";
            if(game.Bag>0 && game.Transit<=0 && (game.Packed+game.Sold==game.Count || !game.Paid(game.Port) && game.OrderLeft==0 && !game.CanClaim(game.Port)))
                return game.Level(Module.Bee)>=2 ? (useTouch ? "Send" : "Q")+"   Deliver the last load" : "Press the last load to finish";
            if(game.Lit && game.Sold==game.Count) return "Clean sweep    ·    Board at the south pier";
            if(game.Lit) return $"Relay lit    ·    {game.Count-game.Sold:N0} left for a clean sweep";
            if(game.HarvestReady && !game.Equipped)
                return $"Workshop    /    {Voyage.Modules[game.Shortfall]} rank {game.Required((Module)game.Shortfall)} required";
            if(game.Ready) return game.NearLight ? useTouch ? "Tap Light" : "E   Light the relay" : "";
            if(game.Transit>0) return "";
            if(game.NearPress && game.Cash>0 && game.Ranks<3) return useTouch ? "Shop   ·   Fit an upgrade" : "E   Open workshop";
            if(game.Sold+game.Packed>=game.Goal && game.NeedsType) return "Map    ·    Choose Crop to follow the remaining quota";
            if(game.Sold+game.Packed>=game.Goal && game.Contacts<game.Pins.Length) return "Collect beneath the brass rings";
            if(game.Bag>0 && (game.Sold<game.Goal && game.Sold+game.Packed>=game.Goal || game.SpecialtySold<game.Quota && !game.NeedsType))
                return game.Level(Module.Bee)>=2 ? useTouch ? "Send your load" : "Q   Send your load" : "Take the last load to the press";
            if(game.Port>0 && game.Cut<180 && !game.Special)
                return (useTouch ? "Tool" : "R")+"   Try the "+Route.Specialty[game.Region];
            if(game.Port==0 && game.Turnovers==1 && game.Sold>0 && game.Level(Module.Head)>0 && game.OrderLeft>0)
                return (useTouch ? "Orders" : "J    Orders")+"    ·    Mark an optional job for bonus tokens";
            if(game.Cut==0 && game.Port==0) return useTouch ? "Drag to move and look    ·    "+(tapTools ? "Tap" : "Hold")+" Mow" : "WASD   Move       Left click   Mow";
            if(!game.AutoBag && game.Sold==0 && game.Bag==0 && game.Port==0) return (tapTools ? "Tap " : "Hold ")+(useTouch ? "Collect to pick up clippings" : "right click to collect");
            if(game.Sold==0 && game.Bag>=32 && game.Level(Module.Bee)<2) return "Walk to the press to sell";
            if(game.Cash>=80 && game.Level(Module.Head)==0) return useTouch ? "Shop    ·    Fit a reel mower" : "Tab   Fit a reel mower";
            if(!game.AutoBag && game.Time<27 && game.Bag>0 && !useTouch) return tapTools ? "Tap each button to start or stop" : "Hold both buttons to cut and collect";
            return "";
        }
        void Waypoint(Vector3 point,string title,Color c)
        {
            var v=view.WorldToViewportPoint(point);
            float x=v.x*W,y=H-v.y*H;
            if(v.z<0) x=x<W*.5f ? W : 0;
            bool left=x<84,right=x>W-84;
            x=Mathf.Clamp(x,84,W-84); y=left || right || v.z<=0 ? H*.49f : Mathf.Clamp(y,148,H-160);
            string name=(left?"<   ":"")+title+"   "+Mathf.CeilToInt(game.Distance(point.x,point.z))+" m"+(right?"   >":"");
            Box(x-67,y-16,134,32,Alpha(Deep,.77f),16);
            Mid(x-67,y-16,134,32,name,15,c);
        }
    }
}
