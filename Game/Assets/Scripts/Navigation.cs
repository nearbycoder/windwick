using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        bool worldMap,braking,bowView;
        int filter;
        static readonly string[] ChartFilters={"All ports","Unlit","Freight","Tickets","Sweeps","Orders"};
        Navigator assist;
        int assistWatch;
        Vector2 assistOrigin;
        void ToggleAssist()
        {
            if(!game.Afloat) return;
            if(assist!=null) { assist=null; Notify("Manual helm"); return; }
            if(game.Dock==game.Destination) { Notify("Already at the destination pier"); return; }
            assist=new Navigator(game,game.Destination);
            assistWatch=0; guide=null;
            Notify("Course assist    ·    Steer or brake to take over");
        }
        void DriveBoat(Vector2 axes)
        {
            if(braking || axes.sqrMagnitude>.035f) assist=null;
            if(assist==null) {
                game.Helm(axes.x,axes.y,Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || useTouch && axes.y>.85f,braking);
                return;
            }
            if(assistWatch--<=0) {
                assistOrigin=new Vector2(game.BoatX,game.BoatZ);
                assistWatch=225;
            }
            if(assist.Steer(game)) {
                assist=null; Notify(useTouch ? "Pier reached    ·    Tap Dock" : "Pier reached    ·    E to dock");
            } else if(assistWatch<=0 && (new Vector2(game.BoatX,game.BoatZ)-assistOrigin).sqrMagnitude<.25f) {
                assist=null; Notify("Tight channel    ·    Take the helm");
            }
        }
        Fairway guide;
        Vector3 plottedFrom;
        int guideStep;
        void Plot()
        {
            Vector3 boat=sea.Boat;
            if(assist!=null) {
                guide=assist.Course; guideStep=assist.CurrentLeg; plottedFrom=boat;
                return;
            }
            if(guide==null || guide.Port!=game.Destination || (plottedFrom-boat).sqrMagnitude>52*52)
            {
                var coast=game.Coast;
                guide=new Fairway(game.Afloat ? game.BoatX : coast.CX,game.Afloat ? game.BoatZ : coast.DockZ,game.Destination);
                plottedFrom=boat; guideStep=0;
            }
            while(guideStep+1<guide.Count && (GuidePoint(guideStep)-boat).sqrMagnitude<11*11) guideStep++;
        }
        Vector3 GuidePoint(int i) => sea.At(guide.X[i],guide.Z[i]);
        float CourseLength() => guide.Remaining(game.Afloat ? game.BoatX : game.Coast.CX,
            game.Afloat ? game.BoatZ : game.Coast.DockZ,guideStep);
        void CourseLine()
        {
            Plot();
            var from=Project(sea.Boat.x,1,sea.Boat.z);
            for(int j=guideStep;j<guide.Count;j++)
            {
                Vector3 goal=GuidePoint(j);
                var to=Project(goal.x,1,goal.z);
                int ticks=Mathf.CeilToInt((to-from).magnitude/9);
                for(int i=0;i<ticks;i++)
                {
                    Vector2 pt=Vector2.Lerp(from,to,(i+Mathf.Repeat(simClock,1))/ticks);
                    Box(pt.x-2,pt.y-2,4,4,Gold,2);
                }
                from=to;
            }
        }
        void DockAction()
        {
            assist=null;
            if(game.Afloat)
            {
                int freight=game.Parcel;
                if(!game.Disembark()) { Notify("Move within 8 m of a pier"); return; }
                LoadPort(); Show(Page.Field); Save();
                if(freight>=0 && game.Parcel<0) {
                    Notify($"{Voyage.Freight[freight]} signed for    +{Voyage.Shipping(freight):N0} tokens");
                    noticeTime=3.3f;
                } else Notify(Route.Districts[game.Region]+"    ·    "+game.Title);
            }
            else if(game.Board())
            {
                yaw=game.Course; Show(Page.Field);
                trim=pull=false; Save();
            }
        }
        void ChaseBoat(float dt)
        {
            yaw=Mathf.LerpAngle(yaw,game.Course,steady ? 1 : 1-Mathf.Exp(-9*dt));
            var tr=view.transform;
            float boost=Mathf.Clamp01(game.Speed/26);
            if(bowView) {
                view.fieldOfView=steady ? 72 : 72+4*boost;
                tr.rotation=Quaternion.Euler(10,game.Course,0);
                tr.position=sea.Boat+Vector3.up*1.96f+Quaternion.Euler(0,game.Course,0)*Vector3.forward*1.24f;
                yaw=game.Course;
                return;
            }
            view.fieldOfView=steady ? 60 : 58+6*boost;
            tr.rotation=Quaternion.Euler(18.5f,yaw,0);
            tr.position=sea.Boat+Vector3.up*2.15f-tr.forward*(11.8f+boost);
        }
        void SeaHud()
        {
            if(quiet && !useTouch) return;
            if(noticeTime>0) FloatText(W*.5f-230,89,460,44,notice,17,White,TextAnchor.MiddleCenter);
            EdgeFade(-4,-4,465,223);
            int p=game.Destination;
            int dock=game.Dock;
            Plot();
            Vector3 course=GuidePoint(guideStep)-sea.Boat;
            float bearing=Mathf.DeltaAngle(yaw,Mathf.Atan2(course.x,course.z)*Mathf.Rad2Deg);
            FloatText(28,14,380,38,Route.Ports[p],25,White);
            float metres=CourseLength();
            int seconds=Mathf.CeilToInt(metres/game.TopSpeed);
            FloatText(29,53,388,26,dock==p ? "At destination pier" : $"{metres:0} m    ·    {seconds}s at full speed",17,Accent);
            if(game.Parcel>=0) FloatText(29,115,435,31,Voyage.Freight[game.Parcel]+"    /    "+Route.Ports[game.Recipient],16,Gold);
            FloatText(29,84,310,31,$"{(game.Speed<0 ? "R   " : "")}{Mathf.Abs(game.Speed)*3.6f:0} km/h    ·    {Mathf.RoundToInt(game.Course)%360:000}°",17,White);
            if(dock!=p)
            {
                float x=Mathf.Clamp(W*.5f+bearing*W/97,100,W-100);
                string arrow=bearing < -41 ? "‹  " : bearing>41 ? "  ›" : "";
                float stop=game.Speed*game.Speed/(96*(game.On(Voyage.Kit.Propeller) ? 1.65f : 1));
                if(assist==null && game.Speed>5 && metres<stop+8+.55f*game.Speed && Mathf.Abs(bearing)<42) {
                    Box(W*.5f-107,195,214,34,Panel,17);
                    Mid(W*.5f-107,195,214,34,useTouch ? "Brake for pier" : "Space    Brake for pier",16,Coral);
                }
                Box(x-87,149,174,35,Panel,18);
                Mid(x-84,149,168,35,(bearing<0?arrow:"")+Route.Ports[p]+(bearing>0?arrow:""),16,Gold);
            }
            if(dock>=0)
            {
                Box(W*.5f-149,H-123,298,45,Panel,25);
                Mid(W*.5f-149,H-123,298,45,(useTouch ? "Dock   " : "E    Dock at ")+Route.Ports[dock],18,Gold);
            }
            if(assist!=null || dock!=p) {
                string title=assist!=null ? "Manual helm" : "Course assist";
                if(useTouch) {
                    if(Button(W-199,101,166,44,title,assist!=null,true,17)) ToggleAssist();
                } else {
                    Box(W-211,28,181,35,Backing,17);
                    Mid(W-211,28,181,35,"P    "+title,16,assist!=null ? Gold : White);
                }
            }
            if(!useTouch)
            {
                GUI.DrawTexture(new Rect(W*.5f-446,H-86,892,100),edge);
                FloatText(0,H-62,W,43,"W / S   Throttle    A / D   Steer    Shift   Boost    Space   Brake    C   View    I   Log    M   Map",17,White,TextAnchor.MiddleCenter);
            }
            else
            {
                var stick=fingerMove<0 ? new Vector2(157,H-184) : origin;
                Box(stick.x-71,stick.y-71,142,142,Alpha(Deep,.42f),71);
                Box(stick.x-32+pad.x*57,stick.y-32-pad.y*57,64,64,Alpha(Milk,.77f),32);
                if(Button(W-306,101,96,44,"View",false,true,16)) bowView=!bowView;
                if(Button(W-411,101,94,44,"Log",false,true,16)) OpenLog();
                if(Button(W-411,36,94,45,"Orders",false,true,16)) Orders(game.Port);
                if(Button(W-306,36,85,45,"Pause",false,true,16)) Show(Page.Pause);
                if(Button(W-211,36,85,45,"Shop",false,true,16)) Show(Page.Workshop);
                if(Button(W-116,36,85,45,"Map",false,true,16)) Show(Page.Chart);
                Box(W-154,H-151,104,104,braking ? Gold : Alpha(Night,.78f),52);
                Mid(W-154,H-151,104,104,"Brake",20,braking ? Night : White);
                if(dock>=0 && Button(W-364,H-132,179,64,"Dock",true)) DockAction();
            }
        }
        void OceanCamera()
        {
            var tr=view.transform;
            tr.rotation=Quaternion.Euler(71,0,0);
            float size=Mathf.Max(602,730/(view.aspect*.737f));
            tr.position=sea.At(617,417)-tr.forward*1320+tr.right*(size*view.aspect*.219f);
            view.orthographicSize=size;
        }
        bool Matches(int port)
        {
            switch(filter) {
                case 1: return !game.Powered(port);
                case 2: return game.Parcel>=0 ? game.Recipient==port : game.Powered(port) && !game.Shipped(port);
                case 3: return game.Stubs(port)<3;
                case 4: return !game.CleanSweep(port);
                case 5: return !game.Paid(port);
                default: return true;
            }
        }
        void OceanChart()
        {
            float side=W-291,sy=H*.5f-278;
            EdgeFade(-10,-8,435,146);
            FloatText(31,19,370,39,"Windwick archipelago",25,White);
            if(filter==0) FloatText(32,57,375,27,$"{game.Lights} of 54 relays lit    ·    Select a destination",16,Accent);
            CourseLine();
            int matches=0;
            for(int i=0;i<Route.Stops;i++)
            {
                var c=Coastline.At(i);
                var location=sea.At(c.CX,c.CZ);
                Vector2 pt=Project(location.x,1,location.z);
                float x=pt.x,y=pt.y+(i==game.Port ? -19 : 17),hitY=pt.y+(i==game.Port ? -33 : -16);
                Color tint=game.Powered(i) ? Accent : game.Visited(i) ? Gold : White;
                bool selected=game.Destination==i, over=Hover(x-21,hitY,42,50);
                bool match=Matches(i);
                if(match) matches++;
                if(game.Recipient==i) Box(x-22,y-20,44,40,Coral,20);
                if(!match && !selected && !over) {
                    Box(x-5,y-5,10,10,Alpha(White,.42f),5);
                    if(Hit(x-21,hitY,42,50)) game.MarkPort(i);
                    continue;
                }
                if(selected || over || game.Powered(i)) Box(x-15,y-13,30,26,selected?Gold:over?White:Accent,14);
                Box(x-13,y-11,26,22,Panel,13);
                Mid(x-13,y-11,26,22,(i+1).ToString(),13,tint);
                if(Hit(x-21,hitY,42,50)) game.MarkPort(i);
            }
            var boat=sea.Boat;
            Vector2 marker=Project(boat.x,1,boat.z);
            Box(marker.x-7,marker.y-7,14,14,White,9);
            Box(marker.x-5,marker.y-5,10,10,Red,7);
            int p=game.Destination;
            float metres=CourseLength();
            Sheet(side,sy,266,556);
            Text(side+20,sy+17,190,33,"Destination",20,White);
            if(Close(side+215,sy+17)) { Show(Page.Field); return; }
            Text(side+20,sy+69,226,37,Route.Ports[p],Route.Ports[p].Length>=14 ? 21:25,Gold);
            Text(side+20,sy+108,220,25,Route.Districts[p/6]+"   ·   "+Mathf.RoundToInt(metres)+" m",16,Soft);
            Text(side+20,sy+140,220,26,game.CleanSweep(p) ? "Clean sweep earned" : game.Powered(p) ? "Beacon lit" : game.Visited(p) ? "In progress" : "Unvisited",16,Accent);
            Box(side+20,sy+184,226,1,Hair);
            int sold=game.PressedAt(p),goal=Route.Goal(p);
            Text(side+20,sy+192,225,25,$"Lamp fuel    {sold:N0} / {goal:N0}",15,White);
            Progress(side+20,sy+222,226,4,(float)sold/goal,Gold);
            int missing=game.MissingRanks(p);
            Text(side+20,sy+239,225,24,missing>0 ? $"Refit   ·   {missing} ranks" : "Equipment ready",15,missing>0 ? Gold : Accent);
            Text(side+20,sy+264,225,25,missing>0 ? $"{game.CostAt(p):N0} tokens needed" : $"Regional lights   {game.RegionLights(p/6)} / 6",15,Soft);
            int remaining=Coastline.At(p).Beds-sold;
            Text(side+20,sy+292,225,25,remaining==0 ? "All pressed" : $"{remaining:N0} unpressed",15,Soft);
            Box(side+20,sy+327,226,1,Hair);
            if(Button(side+20,sy+344,226,38,game.CanClaim(p) ? "Claim order bonus" : "Harbor orders",false,true,16)) { Orders(p); return; }
            if(Button(side+20,sy+392,226,38,"Nearest unlit pier",false,!game.Won,16)) game.MarkPort(game.NearestUnlit());
            if(Button(side+20,sy+491,226,42,game.Afloat ? "Back to boat" : "Island map",true,true,17))
            {
                if(game.Afloat) Show(Page.Field);
                else { worldMap=false; OpenMap(); }
            }
            if(Button(side+20,sy+440,226,38,"Next unlit island",false,!game.Won,16)) game.CycleDestination();
            Box(33,H-52,12,12,Red,6);
            FloatText(52,H-62,158,32,"Boat",16,White);
            float bar=(side-788)*.5f+22;
            Box(bar,H-72,818,52,Panel,26);
            for(int i=0;i<ChartFilters.Length;i++)
                if(Button(bar+8+i*101,H-65,95,38,ChartFilters[i],filter==i,true,15)) filter=i;
            if(Button(bar+617,H-65,193,38,game.Parcel>=0 ? "Plot delivery" : "Ship's log",false,true,16)) {
                if(game.Parcel>=0) { game.MarkPort(game.Recipient); guide=null; }
                else OpenLog(filter==3);
            }
            if(filter!=0) FloatText(33,57,360,27,$"{ChartFilters[filter]}   /   {matches} matching "+(matches==1 ? "port" : "ports"),16,Gold);
        }
    }
}
