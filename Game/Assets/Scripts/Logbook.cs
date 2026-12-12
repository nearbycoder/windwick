using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        int bookPort, hullPreview;
        bool album;
        Page backPage;
        static readonly Color Lilac=RGB("dab8ff");
        static string Clock(long ticks) {
            long seconds=ticks/50;
            return $"{seconds/3600}:{seconds/60%60:00}:{seconds%60:00}";
        }
        void OpenLog(bool tickets=false)
        {
            backPage=page;
            album=tickets;
            bookPort=!tickets && game.Parcel>=0 ? game.Parcel : page==Page.Chart && worldMap ? game.Destination : game.Port;
            Show(Page.Log);
        }
        void CloseLog()
        {
            if(backPage==Page.Orders || backPage==Page.Arrival || backPage==Page.Pause) Show(backPage);
            else Show(Page.Field);
        }
        void PlotPort(int p) {
            game.MarkPort(p); guide=null;
            Show(Page.Chart); worldMap=true;
        }
        int Outstanding(int from)
        {
            for(int j=1;j<=Route.Stops;j++) {
                int p=(from+j)%Route.Stops;
                if(album ? game.Stubs(p)<3 : game.Powered(p) && !game.Shipped(p) && game.Parcel!=p) return p;
            }
            return -1;
        }
        void Logbook()
        {
            float x=(W-952)*.5f,y=(H-592)*.5f,a=x+395;
            Sheet(x,y,952,592);
            Text(x+28,y+15,200,46,"Ship's log",28,White);
            if(Button(x+230,y+20,190,40,$"Freight   {game.Shipments} / 54",!album,true,16)) {
                album=false; if(game.Parcel>=0) bookPort=game.Parcel;
            }
            if(Button(x+430,y+20,190,40,$"Tickets   {game.Tickets} / 54",album,true,16)) album=true;
            Wallet(x+702,y+20);
            if(Close(x+892,y+20)) { CloseLog(); return; }
            int p=bookPort,r=p/6;
            Box(x+28,y+79,896,1,Hair);
            if(Button(x+28,y+97,42,38,"‹")) bookPort=(p+48)%54;
            Mid(x+72,y+96,222,40,Route.Districts[r],20,White);
            if(Button(x+296,y+97,42,38,"›")) bookPort=(p+6)%54;
            for(int j=0;j<6;j++) {
                int id=r*6+j;
                float top=y+148+j*43;
                if(p==id || Hover(x+23,top,320,41)) Box(x+23,top,320,41,Alpha(Mint,p==id ? .14f : .07f),13);
                Mid(x+26,top,41,41,(id+1).ToString("00"),14,p==id ? Accent : Soft);
                Text(x+70,top,178,41,Route.Ports[id],16,p==id ? White : Pale);
                string state=album ? $"{game.Stubs(id)} / 3" : game.Shipped(id) ? "Signed" :
                    game.Parcel==id ? "Aboard" : game.Powered(id) ? "Ready" : "Unlit";
                Text(x+242,top,84,41,state,15,album ? Lilac : game.Parcel==id ? Gold : game.Powered(id) ? Accent : Soft,true,TextAnchor.MiddleRight);
                if(Hit(x+23,top,320,41)) bookPort=id;
            }
            int next=Outstanding(p);
            if(Button(x+28,y+422,100,41,game.Afloat ? "Origin" : "Here",false,true,16)) bookPort=game.Port;
            if(Button(x+136,y+422,203,41,album ? "Next missing ticket" : "Next ready freight",false,next>=0,16)) bookPort=next;
            Box(x+364,y+95,1,368,Hair);
            if(album) AlbumPage(a,y,p);
            else ManifestPage(a,y,p);
            Box(x+28,y+485,896,1,Hair);
            Text(x+32,y+500,235,26,game.CompleteClock ? $"SEASON   {game.Season+1}" : "SINCE IMPORT",14,Soft);
            Text(x+32,y+526,235,43,Clock(game.SeasonTicks),24,White);
            Text(x+226,y+500,220,26,"AT SEA",14,Soft);
            Text(x+226,y+526,230,43,$"{game.Metres/1000:0.00} km   ·   {Clock(game.SeaTicks)}",18,Pale);
            Text(x+474,y+500,215,26,"LAST LIGHT",14,Soft);
            Text(x+474,y+526,217,43,game.FinishTicks==0 ? $"{game.Lights} / 54 lit" : Clock(game.FinishTicks),19,Accent);
            Text(x+688,y+500,235,26,"BEST SEASON",14,Soft);
            Text(x+688,y+526,235,43,game.BestTicks>0 ? Clock(game.BestTicks) : "No time yet",19,Gold);
        }
        void ManifestPage(float a,float y,int p)
        {
            int to=Voyage.SendTo(p);
            Text(a,y+99,518,28,Route.Ports[p].ToUpperInvariant()+"    /    "+Route.Ports[to].ToUpperInvariant(),15,Accent);
            Text(a,y+137,510,49,Voyage.Freight[p],30,White);
            Text(a,y+198,502,92,Voyage.CargoNotes[p/6],18,Pale,false,TextAnchor.UpperLeft,true);
            Text(a,y+285,518,32,game.Shipped(p) ? $"Receipt signed   ·   {Voyage.Shipping(p):N0} tokens paid" :
                $"Dock at {Route.Ports[to]}   ·   +{Voyage.Shipping(p):N0} tokens",18,Gold);
            bool here=p==game.Port && !game.Afloat, loaded=game.Parcel==p;
            string status=loaded ? "Aboard. Other stops are fine. Return the case at its home pier to cancel." :
                game.Shipped(p) ? "This pier has sent its freight for the season." :
                !game.Powered(p) ? "Restore the beacon here to release the shipment." :
                game.Parcel>=0 ? "One case fits aboard. Finish your delivery to "+Route.Ports[game.Recipient]+" first." :
                here ? "The dock crew can load this case now and plot the crossing." : "Visit the sending island to load the case.";
            Text(a,y+327,502,65,status,17,Soft,false,TextAnchor.UpperLeft,true);
            if(here && game.CanLoad) {
                if(Button(a,y+415,247,48,"Load & set course",true,true,18) && game.TakeCase()) {
                    Save(); Show(Page.Field); yaw=180; pitch=14;
                    Notify("Case aboard    ·    Sail to "+Route.Ports[to]);
                }
            } else if(Button(a,y+415,247,48,loaded ? "Plot delivery" : "Show departure",true,true,17)) PlotPort(loaded ? to : p);
            if(here && loaded) {
                if(Button(a+260,y+415,250,48,"Return case",false,true,17) && game.ReturnCase()) Save();
            } else if(game.Parcel>=0 && !loaded) {
                if(Button(a+260,y+415,250,48,"View case aboard",false,true,17)) bookPort=game.Parcel;
            } else if(Button(a+260,y+415,250,48,"Harbor orders",false,true,17)) Orders(p);
        }
        void AlbumPage(float a,float y,int p)
        {
            Text(a,y+99,518,28,$"FERRY ARCHIVE     /     {game.DistrictTickets(p/6)} OF 6 LOCAL TICKETS",15,Lilac);
            Box(a,y+148,510,118,RGB("f4e6c5"),12);
            Box(a+357,y+140,18,18,Deep,9); Box(a+357,y+255,18,18,Deep,9);
            for(int j=0;j<9;j++) Box(a+365,y+165+j*10,2,5,Alpha(Ink,.34f));
            Text(a+22,y+162,310,30,"WINDWICK    /    PASSAGE   "+(p+1).ToString("00"),14,Ink);
            Text(a+21,y+194,330,51,Route.Ports[p],27,Ink);
            for(int j=0;j<3;j++) {
                float cx=a+392+j*34;
                Box(cx,y+181,23,23,Ink,12);
                if(!game.Found(p,j)) Box(cx+3,y+184,17,17,RGB("f4e6c5"),9);
            }
            Mid(a+370,y+211,134,29,game.Stubs(p)==3 ? "COMPLETE" : $"{game.Stubs(p)} OF 3",14,Ink);
            Text(a,y+287,510,68,"Mow and collect beneath the violet tickets. Find all three pieces on an island to add its ticket to your album.",17,Pale,false,TextAnchor.UpperLeft,true);
            int next=0;
            while(next<Voyage.TicketGoals.Length && game.Tickets>=Voyage.TicketGoals[next]) next++;
            Text(a,y+359,517,32,next==Voyage.TicketGoals.Length ? "All eight hull finishes earned" :
                $"Next paint    ·    {Voyage.HullNames[next]} at {Voyage.TicketGoals[next]} "+(next==1 ? "complete ticket" : "complete tickets"),17,Lilac);
            if(!game.Afloat && p==game.Port) {
                if(Button(a,y+415,247,48,"Track ticket pieces",true,game.Stubs(p)<3,17)) { Follow(Search.Ticket); Show(Page.Field); }
            } else if(Button(a,y+415,247,48,"Set course",true,true,17)) PlotPort(p);
            if(Button(a+260,y+415,250,48,"Paint boat",false,true,17)) { hullPreview=game.Hull; Show(Page.Boatyard); }
        }
    }
}
