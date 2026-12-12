using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        static readonly Color Ink=RGB("103541"), Deep=RGB("0c2c36"), Gold=RGB("ffce52"),
            Milk=RGB("fff9de"), Mint=RGB("83ebce"), Pale=RGB("c2dfd9"), Red=RGB("ff895f");
        static Color Alpha(Color c,float a) { c.a=a; return c; }
        static readonly Color Panel=Alpha(Deep,.91f);
        static readonly Color Secondary=RGB("225464"),Disabled=RGB("294956"),Bevel=RGB("c78832");
        Font book,heavy;
        Texture2D logo,shade,mark,helperIcon,pressIcon,relayIcon;
        Texture2D[] badges;
        GUIStyle label;
        float W,H,scale;
        int fingerMove=-1,fingerAim=-1;
        Vector2 pad,origin;
        void InitArt()
        {
            heavy=Resources.Load<Font>("Type/Heavy"); book=Resources.Load<Font>("Type/Book");
            logo=Resources.Load<Texture2D>("Type/Wordmark");
            mark=Icon("mark"); helperIcon=Icon("bee"); pressIcon=Icon("press"); relayIcon=Icon("relay");
            badges=new[]{Icon("head"),Icon("bag"),Icon("fan"),helperIcon,Icon("cart"),relayIcon};
            PrepareOverlay();
            shade=new Texture2D(128,1,TextureFormat.RGBA32,false);
            shade.wrapMode=TextureWrapMode.Clamp;
            for(int i=0;i<128;i++) shade.SetPixel(i,0,Alpha(Deep,Mathf.SmoothStep(.68f,0,i/127f)));
            shade.Apply();
        }
        Texture2D Icon(string id) => Resources.Load<Texture2D>("Icons/"+id);
        static void Box(float x,float y,float w,float h,Color c,float r=0)
        {
            if(w<=0 || h<=0) return;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,Mathf.Min(r,Mathf.Min(h,w)*.5f));
        }
        static void Image(Texture tex,float x,float y,float size)
        {
            if(tex) GUI.DrawTexture(new Rect(x,y,size,size),tex,ScaleMode.ScaleToFit,true);
            else Box(x+size*.14f,y+size*.14f,size*.72f,size*.72f,Gold,size);
        }
        void Text(float x,float y,float w,float h,string s,int size,Color c,bool bold=true,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)
        {
            label.font=bold ? heavy : book;
            label.fontSize=size; label.alignment=align; label.normal.textColor=c; label.wordWrap=wrap;
            GUI.Label(new Rect(x,y,w,h),s,label);
        }
        void Mid(float x,float y,float w,float h,string s,int size,Color c,bool bold=true)
            => Text(x,y,w,h,s,size,c,bold,TextAnchor.MiddleCenter);
        bool Button(float x,float y,float w,float h,string title,bool primary=false,bool on=true,int size=21)
        {
            var rect=new Rect(x,y,w,h);
            bool hover=on && rect.Contains(Event.current.mousePosition);
            Color fill=primary ? Gold : Secondary;
            if(hover) fill=Color.Lerp(fill,Color.white,.15f);
            if(primary && on) Box(x,y+2,w,h,Bevel,h*.5f);
            Box(x,y,w,h,on ? fill : Disabled,h*.5f);
            Mid(x,y,w,h,title,size,on ? primary ? Ink : Milk : Alpha(Pale,.65f));
            return on && GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        void Progress(float x,float y,float w,float h,float t,Color color)
        {
            Box(x,y,w,h,Alpha(Color.black,.34f),h);
            Box(x,y,w*Mathf.Clamp01(t),h,color,h);
        }
        void Wallet(float x,float y)
        {
            Image(mark,x+26,y+5,28);
            Text(x+60,y,104,38,game.Cash.ToString("N0"),19,Gold);
        }
        void OnGUI()
        {
            // All controls have fixed rectangles. Desktop play only paints
            // a HUD, while menus and touch still receive pointer events.
            var type=Event.current.type;
            if(type==EventType.Layout || Playing && !useTouch && type!=EventType.Repaint) return;
            if(label==null) label=new GUIStyle{clipping=TextClipping.Clip};
            Rect safe=Screen.safeArea;
            if(safe.width<=0 || safe.height<=0) safe=new Rect(0,0,Screen.width,Screen.height);
            scale=Mathf.Min(safe.width/1280f,safe.height/760f);
            W=safe.width/scale; H=safe.height/scale;
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,Vector3.one*scale);
            GUI.depth=-1;
            if(page==Page.Inspect) { Showroom(); return; }
            if(page==Page.Boatyard) { Boatyard(); return; }
            if(page==Page.Title) { Title(); return; }
            if(Playing) {
                if(game.Afloat) SeaHud(); else Hud();
                if(showFrames && (!quiet || useTouch) && meter.Label.Length>0) {
                    float x=useTouch ? W*.5f-105 : 24;
                    // Keep the dock prompt above the touch readout. The desktop
                    // helm has a long keyboard guide across the bottom edge.
                    float y=game.Afloat ? H-(useTouch ? 61 : 123) : H-(useTouch ? 100 : 63);
                    Box(x,y,210,34,Backing,17);
                    Mid(x,y,210,34,meter.Label,15,White);
                }
                return;
            }
            if(page==Page.Chart) { Chart(); return; }
            if(page==Page.Arrival) { Arrival(); return; }
            Box(-W,-H,W*3,H*3,Alpha(Deep,.35f));
            if(page==Page.Workshop) Workshop();
            if(page==Page.Bagging) Bagging();
            if(page==Page.Orders) Ledger();
            if(page==Page.Log) Logbook();
            if(page==Page.Kits) Kits();

            if(page==Page.Pause) Pause();
            if(page==Page.Reset) ResetPanel();
            if(page==Page.Replant) Replant();
        }
        void Title()
        {
            GUI.DrawTexture(new Rect(-30,0,W*.72f,H),shade);
            float x=W*.068f,y=H*.46f-181;
            GUI.DrawTexture(new Rect(x-23,y,531,159),logo);
            float button=y+288;
            string story=hasJourney ? game.Won ? "The ferries are running. Return to port to begin another season." :
                game.Afloat ? $"At sea near {game.Title}. {game.Lights} of 54 lights restored." :
                $"Resume the voyage at {game.Title}.  {game.Sold:N0} cuttings pressed and {game.Contacts} of {game.Pins.Length} contacts found." :
                "Mow wild meadows, refit your tools and sail between 54 islands. Relight the beacons to guide the ferry home.";
            Text(x+5,y+154,420,119,story,22,Alpha(Deep,.9f),true,TextAnchor.MiddleLeft,true);
            Text(x+4,y+152,420,119,story,22,Milk,true,TextAnchor.MiddleLeft,true);
            if(Button(x+4,button,224,56,hasJourney ? "Continue" : "Begin voyage",true,true,22)) StartVoyage();
            if(hasJourney && Button(x+242,button,164,56,"New voyage",false,true,21)) Show(Page.Reset);
            #if !UNITY_WEBGL && !UNITY_ANDROID && !UNITY_IOS
            FloatText(x+4,H-67,100,36,"Quit",17,Pale);
            if(GUI.Button(new Rect(x+4,H-67,100,36),GUIContent.none,GUIStyle.none)) Application.Quit();
            #endif
        }
        static bool Hit(float x,float y,float w,float h)
            => GUI.Button(new Rect(x,y,w,h),GUIContent.none,GUIStyle.none);
        static bool Hover(float x,float y,float w,float h)
            => new Rect(x,y,w,h).Contains(Event.current.mousePosition);
        void Sheet(float x,float y,float w,float h)
        {
            Box(x-3,y+6,w+6,h,Alpha(Deep,.19f),28);
            Box(x-1,y-1,w+2,h+2,Alpha(Mint,.27f),24);
            Box(x,y,w,h,Alpha(Night,.95f),23);
        }
        bool Close(float x,float y)
        {
            if(Hover(x,y,36,36)) Box(x,y,36,36,Hair,18);
            Mid(x,y-1,36,36,"×",28,Soft,false);
            return Hit(x,y,36,36);
        }
        void Bagging()
        {
            float x=(W-730)*.5f,y=(H-355)*.5f;
            Sheet(x,y,730,355);
            Text(x+30,y+19,350,42,"Bagging add-ons",28,White);
            Wallet(x+485,y+21);
            if(Close(x+673,y+21)) { Show(Page.Workshop); return; }
            Text(x+31,y+65,670,25,"Optional equipment    /    The handlebar dial shows how full your catcher is.",16,Soft,false);
            for(int i=0;i<2;i++)
            {
                int cost=i==0 ? Voyage.LinkCost : Voyage.CompactorCost;
                int need=i==0 ? Voyage.LinkLights : Voyage.CompactorLights;
                bool fitted=game.Bagger>i, available=game.Bagger==i && game.BaggerAvailable;
                float top=y+106+91*i;
                Box(x+30,top,670,1,Hair);
                Image(badges[i==0 ? 2 : 1],x+28,top+18,51);
                Text(x+94,top+9,326,30,i==0 ? "Auto-bagger" : "Grass compactor",20,White);
                Text(x+94,top+37,424,23,i==0 ? "Hold Mow to cut and collect in a single pass." : "Carry 50% more with every size of catcher.",16,Soft,false);
                string state=fitted ? (i==0 ? (game.AutoBag ? "On" : "Off")+(useTouch ? "" : "    ·    T to switch in the field") : $"Fitted    ·    {game.Capacity:N0} cuttings per load") :
                    game.Season==0 && game.Lights<need ? $"Light {need} beacons    ·    {game.Lights} / {need}" :
                    game.Bagger<i ? "Fit the auto-bagger first" : "Available";
                Text(x+94,top+60,425,23,state,14,fitted || available ? Accent : Gold);
                if(!fitted) {
                    if(Button(x+532,top+24,165,42,(available ? "Fit   " : "")+cost.ToString("N0")+" tokens",
                        true,available && game.Cash>=cost,16) && game.FitBagger()) Save();
                }
                else if(i==0) {
                    if(Button(x+532,top+24,165,42,game.AutoBag ? "Switch off" : "Switch on",false,true,17))
                    { game.ToggleBagger(); Save(); }
                }
                else Mid(x+532,top+24,165,42,"Installed",17,Accent);
            }
            Box(x+30,y+288,670,1,Hair);
            if(Button(x+28,y+301,166,37,"Back to shop",false,true,16)) Show(Page.Workshop);
            Text(x+212,y+303,481,33,"You can always collect loose grass separately.",15,Soft,false,TextAnchor.MiddleRight);
        }
        void Workshop()
        {
            float x=(W-816)*.5f,y=(H-546)*.5f;
            Sheet(x,y,816,546);
            Text(x+29,y+14,350,48,"Workshop",29,White);
            Text(x+29,y+58,740,25,game.Equipped ? "Beacon equipment ready. Pick a rank or inspect your mower." :
                "Fit the ranks marked in gold to power this beacon.",16,Soft,false);
            if(!game.Equipped && game.RefitCost>game.Price((Module)game.Shortfall)) {
                int quote=game.RefitCost;
                if(Button(x+534,y+56,254,33,$"Fit all required   ·   {quote:N0}",false,game.Cash>=quote,15) && game.Refit()) Save();
            }
            if(Button(x+190,y+22,146,34,"Inspect mower",false,true,16)) { Inspect(); return; }
            if(Button(x+345,y+22,157,34,"Bagging add-ons",false,true,16)) { Show(Page.Bagging); return; }
            if(Button(x+511,y+22,84,34,"Kits",false,true,16)) {
                lateKits=(game.GoalKit>=0 ? game.GoalKit : game.ReadyKit)>=4;
                Show(Page.Kits); return;
            }
            if(game.ReadyKit>=0) Box(x+583,y+20,9,9,Gold,5);
            if(game.BaggerAvailable && game.Cash>=game.BaggerPrice) Box(x+489,y+20,9,9,Gold,5);
            Wallet(x+576,y+19);
            if(Close(x+758,y+20)) Show(Page.Field);
            string details=game.SavingsTarget==0 ? "Select a part name to track its token cost while you mow." :
                $"Tracking {game.SavingsName}    ·    Select its name again to stop tracking.";
            for(int i=0;i<Voyage.Tracks;i++)
            {
                Module id=(Module)i;
                int tier=game.Level(id), price=game.Price(id), needed=game.Required(id);
                bool required=tier<needed, afford=game.Cash>=price;
                float yy=y+96+i*65;
                bool hover=Hover(x+13,yy,790,65);
                Box(x+27,yy,762,1,Hair);
                if(hover) Box(x+14,yy+1,788,64,Alpha(Mint,.065f),13);
                if(required) Box(x+14,yy+18,3,30,Gold,2);
                bool watch=game.GoalModule==i;
                if(watch) Box(x+22,yy+4,223,57,Alpha(Accent,.11f),10);
                if(Hit(x+24,yy+5,220,55)) { game.TrackModule(id); Save(); return; }
                Image(badges[i],x+29,yy+10,45);
                Text(x+89,yy+6,193,30,Voyage.Modules[i]+(watch ? "   ·   Goal" : ""),19,watch ? Accent : required?Gold:White);
                Text(x+89,yy+32,204,24,required ? $"Rank {tier}   /   Need {needed}" : $"Rank {tier}",15,required ? Gold : Soft,false);
                Text(x+266,yy+6,308,29,game.Item(id,1),18,White);
                Text(x+266,yy+31,310,25,game.NextEffect(id),15,Pale,false);
                if(hover) details="Equipped   "+game.Item(id)+"     ·     "+(required ? $"Beacon needs {Voyage.Modules[i]} rank {needed}" : "Each purchase adds one rank.");
                if(Hover(x+24,yy+5,220,55)) details=watch ? "Stop tracking this upgrade" :
                    $"Track {game.Item(id,1)}    ·    "+(afford ? "Ready to fit" : $"{price-game.Cash:N0} more tokens needed");
                if(tier>needed)
                {
                    bool refund=game.CanRefund(id);
                    Mid(x+557,yy+13,78,39,"Refund",14,refund ? Soft : Alpha(Soft,.4f),false);
                    if(Hover(x+557,yy+13,78,39)) details=refund ? "Return one spare rank for its full token price." : "This rank is in use by a delivery, your bag or another beacon.";
                    if(refund && Hit(x+557,yy+13,78,39)) { game.Refund(id); Save(); return; }
                }
                float bx=x+646;
                bool hot=afford && Hover(bx,yy+11,143,43);
                Color color=required ? Gold : Accent;
                Box(bx,yy+12,143,41,afford ? hot ? White : color : Alpha(Soft,.085f),22);
                Text(bx+13,yy+12,33,41,"Fit",15,afford?Ink:Alpha(Soft,.62f));
                Image(mark,bx+43,yy+22,21);
                Text(bx+64,yy+12,68,41,price.ToString("N0"),15,afford?Ink:Soft,true,TextAnchor.MiddleCenter);
                if(afford && Hit(bx,yy+9,143,47) && game.Buy(id)) { Save(); return; }
            }
            Box(x+27,y+486,762,1,Hair);
            Mid(x+19,y+495,778,38,details,15,Pale,false);
        }
        void Pause()
        {
            float x=W*.5f-320,y=H*.5f-328;
            Sheet(x,y,640,656);
            if(Button(x+32,y+23,174,37,"Ship’s log",false,true,17)) { OpenLog(); return; }
            if(Button(x+217,y+23,140,37,"Orders",false,true,17)) { Orders(game.Port); return; }
            int minute=(int)(Harbor.Hour(game.Time)*60);
            if(Button(x+369,y+23,235,37,daylight ? "Fixed daylight" :
                $"Island time    {minute/60:00}:{minute%60:00}",false,true,16)) daylight=!daylight;
            Text(x+33,y+79,575,81,Route.Stories[game.Region],17,Soft,false,TextAnchor.UpperLeft,true);
            Box(x+32,y+163,576,1,Hair);
            Text(x+34,y+177,575,68,game.Afloat ?
                (useTouch ? "Drive with the stick. Tap Map to set a destination and Dock at a pier." : "W / S   Throttle and reverse      A / D   Steer      Shift   Boost\nE   Dock     M   Chart     P   Course assist     Space   Brake     J   Orders     I   Log") : useTouch ? "Drag left to move and right to look. Mow and collect beneath brass rings. Return to the press to earn tokens." :
                "WASD  Walk    Shift  Run    Space  Mow    F  Collect    E  Use    C  View\nZ  Row pace    N  Track    T  Auto-bag    R  Tool    Q  Send    G  Press\nX  Drive row   U  Turn   K  Snap   L  Lock   J  Orders   I  Log",
                16,White,true,TextAnchor.MiddleLeft,true);
            Box(x+32,y+258,576,1,Hair);
            Text(x+34,y+275,220,34,$"Look speed    {sensitivity:0.0}x",17,Pale);
            if(Button(x+501,y+275,47,34,"−",false,true,18)) sensitivity=Mathf.Max(.2f,sensitivity-.2f);
            if(Button(x+558,y+275,47,34,"+",false,true,18)) sensitivity=Mathf.Min(3,sensitivity+.2f);
            Text(x+34,y+321,224,37,"Camera motion",17,Pale);
            if(Button(x+218,y+321,84,37,steady ? "Off":"On",false,true,16)) steady=!steady;
            Text(x+375,y+321,126,37,"Graphics",17,Pale);
            if(Button(x+504,y+321,100,37,eco ? "Eco" : "High",false,true,16))
            {
                eco=!eco; QualitySettings.antiAliasing=eco ? 0 : 4;
                harbor.Release(); harbor=new Harbor(game,eco);
            }
            Text(x+34,y+371,160,37,"Tool buttons",17,Pale);
            if(Button(x+218,y+371,84,37,tapTools ? "Tap":"Hold",false,true,16)) tapTools=!tapTools;
            Text(x+375,y+371,126,37,"Row pace",17,Pale);
            if(Button(x+504,y+371,100,37,pace ? "On" : "Off",false,true,16)) pace=!pace;
            Text(x+34,y+421,184,37,$"Field of view    {fov:0}°",17,Pale);
            if(Button(x+218,y+421,39,37,"−",false,true,18)) fov=Mathf.Max(55,fov-4);
            if(Button(x+263,y+421,39,37,"+",false,true,18)) fov=Mathf.Min(87,fov+4);
            Text(x+375,y+421,126,37,"Cut rate",17,Pale);
            if(Button(x+504,y+421,100,37,readout ? "On" : "Off",false,true,16)) readout=!readout;
            Text(x+34,y+471,184,37,"Lock heading",17,Pale);
            if(Button(x+218,y+471,84,37,lineLock ? "On" : "Off",false,!game.Afloat,16)) LockLine();
            Text(x+375,y+471,126,37,"Next turn",17,Pale);
            if(Button(x+504,y+471,100,37,leftNext ? "Left" : "Right",false,!game.Afloat,16)) leftNext=!leftNext;
            if(game.Won && !game.Afloat && Button(x+342,y+276,143,34,"Finale",false,true,16)) Show(Page.Arrival);
            Text(x+34,y+520,168,37,"Frame target",17,Pale);
            if(Button(x+218,y+520,84,37,$"{frameCap} fps",false,true,15)) CycleRate();
            Text(x+375,y+520,126,37,"Frame stats",17,Pale);
            if(Button(x+504,y+520,100,37,showFrames ? "On" : "Off",false,true,16)) showFrames=!showFrames;
            if(Button(x+34,y+587,189,45,"Resume",true,true,18)) { Save(); Show(Page.Field); }
            if(Button(x+237,y+587,179,45,game.Afloat ? bowView ? "Chase view" : "Bow view" : raised ? "Lower view" : "Raise view",false,true,17)) {
                if(game.Afloat) bowView=!bowView; else raised=!raised;
            }
            if(Button(x+430,y+587,174,45,"Save & leave",false,true,17)) { Save(); Show(Page.Title); }
        }
        void ResetPanel()
        {
            float x=W*.5f-334,y=H*.5f-153;
            Box(x,y,668,306,Panel,28);
            Text(x+34,y+25,600,64,"Start a new voyage?",34,Milk);
            Text(x+35,y+101,593,65,"This replaces your current voyage and all your upgrades.",21,Pale,false,TextAnchor.UpperLeft,true);
            if(Button(x+34,y+205,283,60,"Keep current save",true)) Show(Page.Title);
            if(Button(x+337,y+205,292,60,"Start over"))
            {
                game=new Voyage(); lastSave=""; recovered=false;
                PlayerPrefs.DeleteKey(Slot); PlayerPrefs.DeleteKey(Slot+".backup");
                LoadPort(); StartVoyage();
            }
        }
        void Replant()
        {
            float x=(W-652)*.5f,y=(H-318)*.5f;
            Sheet(x,y,652,318);
            Text(x+32,y+22,560,43,$"Plant season {game.Season+2}?",28,White);
            Text(x+33,y+83,583,79,"Fields regrow. Lights, orders and shipments reset. You keep tokens, equipment, tickets, paints, flags and sweeps.",19,Soft,false,TextAnchor.UpperLeft,true);
            int pending=game.Unclaimed;
            Text(x+33,y+164,584,56,pending>0 ? $"You have {pending:N0} tokens in unclaimed orders. Starting over forfeits them." :
                game.Parcel>=0 ? "Your undelivered case will return to its sender." : "All available payments collected.",17,pending>0 ? Gold : Accent,true,TextAnchor.MiddleLeft,true);
            if(Button(x+30,y+243,188,46,"Go back",false,true,17)) Show(Page.Arrival);
            if(Button(x+230,y+243,178,46,"Claim all",false,pending>0,17)) {
                game.ClaimAll(); Save();
            }
            if(Button(x+420,y+243,200,46,"Plant season",true,true,17)) NewSeason();
        }
        void Arrival()
        {
            GUI.DrawTexture(new Rect(-25,0,W*.68f,H),shade);
            float x=W*.069f,y=H*.5f-160;
            FloatText(x,y,480,28,$"BEACON   {game.Lights} / {Voyage.Stages}      ·      SEASON   {game.Season+1}",15,Accent);
            FloatText(x,y+37,500,56,game.Won ? "The ferry is home" : game.Title+" shines",34,Milk);
            int unlock=System.Array.IndexOf(Voyage.KitGates,game.Lights);
            if(unlock>=0 && !game.Fitted((Voyage.Kit)unlock))
                FloatText(x,y+398,490,36,"New in Workshop    /    "+Voyage.KitNames[unlock],17,Accent);
            string ending=game.Won ? "All 54 lamps burn above the channel. The first boat back brings the night crew, the mail and a fresh bag of seed." :
                Route.Dispatches[game.Port];
            Text(x+1,y+110,455,104,ending,19,Deep,true,TextAnchor.UpperLeft,true);
            Text(x,y+108,455,104,ending,19,White,true,TextAnchor.UpperLeft,true);
            if(!game.Won && game.CanClaim(game.Port) && Button(x,y+343,204,42,"Claim order bonus",false,true,17)) Orders(game.Port);
            if(Button(x+(game.Won ? 0 : 215),y+(game.Won ? 398 : 343),game.Won ? 250 : 212,42,game.CanLoad ? "Take freight" : "Ship's log",false,true,17)) OpenLog();
            if(game.Won && game.Unclaimed>0 && Button(x+264,y+343,163,42,"Orders",false,true,17)) Orders(NextDue(game.Port));
            FloatText(x,y+214,520,39,game.Won ? $"{game.LifetimeSold:N0} pressed    ·    "+(game.FinishTicks>0 ? Clock(game.FinishTicks) : $"{game.Sweeps} clean sweeps") :
                $"{game.Sold:N0} pressed    ·    Next stop    {Route.Ports[game.Parcel>=0 ? game.Recipient : game.NextPort]}",18,Gold);
            if(Button(x,y+274,302,51,game.Won ? "Plant another season" : "Return to the meadow",true,true,19)) {
                if(game.Won) Show(Page.Replant);
                else { Show(Page.Field); yaw=180; pitch=13; game.MarkPort(game.Parcel>=0 ? game.Recipient : game.NextPort); Notify("Your boat is at the south pier"); }
            }
            if(Button(x+318,y+274,109,51,"Title",false,true,17)) Show(Page.Title);
            if(game.Won && Button(x,y+343,250,42,"Keep exploring",false,true,17)) Show(Page.Field);
        }
        void TouchHud()
        {
            if(Button(W-501,65,81,45,"Log",false,true,17)) OpenLog();
            if(Button(W-411,65,99,45,"Orders",false,true,17)) Orders(game.Port);
            if(Button(W-108,65,86,45,"Shop",false,true,18)) Show(Page.Workshop);
            if(Button(W-203,65,84,45,"Map",false,true,18)) Show(Page.Chart);
            if(Button(W-304,65,90,45,"Pause",false,true,18)) Show(Page.Pause);
            if(Button(W-501,H-259,130,59,turn!=null ? "Stop turn" : leftNext ? "Row left" : "Row right",false,!game.NearDock,17)) {
                if(turn!=null) turn=null; else StartTurn();
            }
            if(Button(W-501,H-335,130,59,drive!=null ? "Stop row" : trim ? "Drive row" : "Snap 45°",false,!game.NearDock && turn==null,17)) {
                if(drive!=null || trim) ToggleDrive(); else SquareUp();
            }
            if(game.Port>0 && Button(W-360,H-259,130,59,"Tool")) SwitchAttachment();
            if(game.Level(Module.Dynamo)>=2 && Button(W-360,H-335,130,59,"Press")) FieldPost();
            if(game.NearDock && Button(W-207,H-335,165,62,"Board",true)) DockAction();
            if(!game.Lit && game.NearLight && game.Ready && Button(W-207,H-335,165,62,"Light",true)) useAction=true;
            if(game.Level(Module.Bee)>=2 && Button(W-211,H-259,163,59,game.Transit>0 ? "In flight" : "Send",false,game.Transit==0 && game.Bag>0)) sendAction=true;
            var stick=fingerMove<0 ? new Vector2(157,H-184) : origin;
            Box(stick.x-71,stick.y-71,142,142,Alpha(Deep,.31f),71);
            Box(stick.x-32+pad.x*57,stick.y-32-pad.y*57,64,64,Alpha(Milk,.6f),32);
            Box(W-327,H-175,118,118,trim ? Milk : Alpha(Gold,.83f),59);
            Mid(W-327,H-175,118,118,game.AutoBag ? "Mow + bag" : "Mow",game.AutoBag ? 18:22,Ink);
            Box(W-169,H-175,118,118,pull ? Milk : Alpha(Mint,.81f),59);
            Mid(W-169,H-175,118,118,"Collect",21,Ink);
        }
        void TouchInput()
        {
            if(scale<=0) return;
            braking=false;
            if(!tapTools) trim=pull=false;
            Rect safe=Screen.safeArea;
            for(int i=0;i<Input.touchCount;i++)
            {
                var a=Input.GetTouch(i);
                var pos=new Vector2(a.position.x-safe.x,safe.yMax-a.position.y)/scale;
                if(a.phase==TouchPhase.Ended || a.phase==TouchPhase.Canceled)
                {
                    if(a.fingerId==fingerMove) { fingerMove=-1; pad=Vector2.zero; }
                    if(a.fingerId==fingerAim) fingerAim=-1;
                    continue;
                }
                if(a.fingerId!=fingerMove && a.fingerId!=fingerAim)
                {
                    if(game.Afloat && pos.x>W-380 && pos.y>H-180)
                    { braking|=(pos-new Vector2(W-102,H-99)).sqrMagnitude<64*64; continue; }
                    if(pos.x>W-345 && pos.y>H-185)
                    {
                        if(!tapTools) { trim|=pos.x<W-180; pull|=pos.x>=W-180; }
                        else if(a.phase==TouchPhase.Began) { if(pos.x<W-180) trim=!trim; else pull=!pull; }
                        continue;
                    }
                    if(pos.y<231 || pos.x>W-508 && pos.y>H-348) continue;
                    if(a.phase==TouchPhase.Began)
                    {
                        if(pos.x<W*.45f && fingerMove<0) { origin=pos; fingerMove=a.fingerId; }
                        else if(fingerAim<0) fingerAim=a.fingerId;
                    }
                }
                if(a.fingerId==fingerMove) {
                    var delta=new Vector2(pos.x-origin.x,origin.y-pos.y);
                    pad=delta.normalized*Mathf.InverseLerp(7,74,delta.magnitude);
                }
                if(a.fingerId==fingerAim && !game.Afloat)
                {
                    if(!lineLock && drive==null && turn==null) yaw+=a.deltaPosition.x*sensitivity*.18f/scale;
                    pitch=Mathf.Clamp(pitch-a.deltaPosition.y*sensitivity*.18f/scale,-70,79);
                }
            }
        }
    }
}
