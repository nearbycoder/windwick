using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        enum Search { Beacon, Order, Loose, Ticket, Crop }
        Search search;
        int ledgerPort;
        bool dispatch;
        static readonly Color Coral=RGB("ffab85");
        void Orders(int port) { ledgerPort=port; dispatch=false; Show(Page.Orders); }
        int NextDue(int from)
        {
            for(int i=1;i<=Route.Stops;i++) {
                int p=(from+i)%Route.Stops;
                if(game.CanClaim(p)) return p;
            }
            return -1;
        }
        void Follow(Search kind)
        {
            placed=false; search=kind;
            focusBed=kind==Search.Ticket ? game.NextStub() : kind==Search.Order && game.OrderLeft==0 ? -1 :
                game.FindPatch(kind==Search.Beacon,kind==Search.Order,kind==Search.Loose,kind==Search.Crop);
            if(focusBed<0) {
                search=Search.Beacon;
                if(kind==Search.Ticket) return;
                if(kind==Search.Crop) {
                    Notify(game.SpecialtySold<game.Quota ? "Quota gathered    ·    Deliver the cuttings" : "Local crop quota complete");
                    return;
                }
                if(kind==Search.Order && game.CanClaim(game.Port)) {
                    Notify("Order ready    ·    Claim payment in Orders"); return;
                }
                Notify(kind==Search.Loose ? "All loose grass collected" : game.Packed>0 ? "Deliver the last load" : "All cuttings delivered");
            }
        }
        void Ledger()
        {
            float x=(W-920)*.5f,y=(H-552)*.5f;
            Sheet(x,y,920,552);
            Text(x+30,y+17,320,44,"Harbor orders",29,White);
            Text(x+256,y+22,340,36,$"Season {game.Season+1}    /    {game.Orders} of 54 paid",16,Accent);
            int pending=game.Unclaimed;
            if(pending>0 && Button(x+461,y+21,207,38,$"Claim all   {pending:N0}",false,true,16)) {
                int amount=game.ClaimAll();
                if(amount>0) { Notify($"Orders paid    +{amount:N0} tokens"); Save(); }
            }
            Wallet(x+665,y+20);
            if(Close(x+858,y+20)) { Show(Page.Field); return; }
            int p=ledgerPort, region=p/6;
            Box(x+30,y+76,860,1,Hair);
            if(Button(x+30,y+93,42,36,"‹")) { ledgerPort=(p+48)%54; dispatch=false; }
            Mid(x+77,y+91,199,40,Route.Districts[region],20,White);
            if(Button(x+281,y+93,42,36,"›")) { ledgerPort=(p+6)%54; dispatch=false; }
            for(int j=0;j<6;j++) {
                int id=region*6+j;
                float top=y+148+49*j;
                bool here=id==p, due=game.CanClaim(id);
                if(here || Hover(x+24,top,306,46)) Box(x+24,top,306,46,Alpha(Mint,here ? .15f : .072f),13);
                Mid(x+26,top,43,46,(id+1).ToString("00"),15,here ? Accent : Soft);
                Text(x+72,top,159,46,Route.Ports[id],16,here ? White : Pale);
                Text(x+226,top,88,46,game.Paid(id) ? "Paid" : due ? "Claim" :
                    $"{Mathf.FloorToInt(100f*game.OrderAt(id)/Voyage.Target(id))}%",15,game.Paid(id) ? Accent : due ? Gold : Soft,true,TextAnchor.MiddleRight);
                if(Hit(x+24,top,306,46)) { ledgerPort=id; dispatch=false; }
            }
            Box(x+350,y+92,1,431,Hair);
            float a=x+379;
            Text(a,y+92,500,27,Route.Ports[p].ToUpperInvariant()+"     /     "+Voyage.Clients[region],15,Accent);
            Text(a,y+124,499,49,dispatch ? "Beacon report" : Voyage.OrderNames[p%6],28,White);
            Text(a,y+180,490,84,dispatch ? Route.Dispatches[p] : Voyage.Briefs[p%6]+
                " Press 90% of the marked grass for a bonus. The same load fuels the lamp.",17,Soft,false,TextAnchor.UpperLeft,true);
            int target=Voyage.Target(p),sold=game.OrderAt(p);
            Text(a,y+274,347,30,$"{Mathf.Min(sold,target):N0} / {target:N0} pressed",19,Coral);
            Text(a+301,y+274,193,30,$"{Voyage.Fee(p):N0} tokens",18,Gold,true,TextAnchor.MiddleRight);
            Progress(a,y+314,494,6,(float)sold/target,Coral);
            bool local=p==game.Port && !game.Afloat;
            string status=game.Paid(p) ? "Paid this season" : game.CanClaim(p) ? "Payment ready at any port" :
                local ? $"{game.OrderPacked:N0} in transit or bagged    ·    {game.OrderLeft:N0} left to collect" :
                game.Powered(p) ? "Beacon restored" : $"Beacon needs {game.MissingRanks(p)} more equipment ranks";
            Text(a,y+329,499,29,status,16,Soft);
            if(game.CanClaim(p)) {
                if(Button(a,y+380,248,45,"Claim payment",true,true,18) && game.Claim(p)) {
                    if(local && search==Search.Order) { focusBed=-1; search=Search.Beacon; }
                    Save();
                }
            } else if(local) {
                if(Button(a,y+380,248,45,game.Paid(p) ? "Paid" : game.OrderLeft==0 ? "Deliver the load" : "Track this plot",true,game.OrderLeft>0 && !game.Paid(p),17))
                { Follow(Search.Order); Show(Page.Field); }
            } else if(Button(a,y+380,248,45,"Set course",true,true,17)) {
                game.MarkPort(p); Show(Page.Chart); worldMap=true; guide=null;
            }
            if(Button(a+261,y+380,233,45,dispatch ? "View request" : "Read dispatch",false,game.Powered(p),16)) dispatch=!dispatch;
            Box(x+30,y+464,860,1,Hair);
            int duePort=NextDue(p);
            if(Button(x+31,y+482,133,42,"Local order",false,true,16)) { ledgerPort=game.Port; dispatch=false; }
            if(Button(x+174,y+482,153,42,"Next payment",false,duePort>=0,16)) { ledgerPort=duePort; dispatch=false; }
            int lights=game.RegionLights(region);
            Text(a,y+471,260,28,$"{lights} / 6 district lights",16,lights==6 ? Gold : Pale);
            Text(a,y+499,260,27,game.Pennant(region) ? "Signal flag earned" : $"{game.DistrictPaid(region)} / 6 orders for a boat flag",15,Accent);
            if(Button(a+267,y+482,227,42,"Freight & tickets",false,true,17)) { OpenLog(); bookPort=p; }
        }

        static readonly string[] KitHelp={
            "Reach 85 cm farther when gathering loose clippings.",
            "Bumble rank 2 sends loads that finish a job or field.",
            "Choose which side of the mower the rover works.",
            "Accelerate and brake 65% harder on the water.",
            "Bumble finds clippings 2.4 m farther from you.",
            "Cut Bumble’s delivery time by 40% on new trips.",
            "Pick up twice as much per brush stroke with faster suction.",
            "Open regional cutters to the full width of your wide deck."};
        bool lateKits;
        static readonly int[] KitBadges={2,3,4,5,3,3,2,0};
        void Kits()
        {
            float x=(W-792)*.5f,y=(H-514)*.5f;
            Sheet(x,y,792,514);
            Text(x+30,y+19,325,42,"Field & marine kits",28,White);
            Wallet(x+551,y+21);
            if(Close(x+736,y+22)) { Show(Page.Workshop); return; }
            if(Button(x+317,y+22,119,37,"6–24 lights",!lateKits,true,15)) lateKits=false;
            if(Button(x+443,y+22,119,37,"30–48 lights",lateKits,true,15)) lateKits=true;
            for(int row=0;row<4;row++) {
                int i=row+(lateKits ? 4 : 0);
                float top=y+82+88*row;
                var k=(Voyage.Kit)i;
                bool installed=game.Fitted(k), available=game.Available(k);
                int cost=Voyage.KitCosts[i],gate=Voyage.KitGates[i];
                Box(x+30,top,732,1,Hair);
                Image(badges[KitBadges[i]],x+24,top+18,50);
                bool track=game.GoalKit==i;
                if(!installed && Hit(x+28,top+3,284,77)) { game.TrackKit(k); Save(); }
                Text(x+90,top+8,248,29,Voyage.KitNames[i]+(track ? "   ·   Goal" : ""),18,track ? Accent : White);
                Text(x+322,top+8,221,29,installed ? game.On(k) ? "Active" : "Off" :
                    available ? "Available" : $"{game.Lights} / {gate} lights",15,installed || available ? Accent : Gold);
                if(installed && (i==1 || i==2)) {
                    bool send=i==1;
                    string mode=send ? $"Send at {game.DispatchAt}%" : game.WingLeft ? "Left side" : "Right side";
                    if(Button(x+90,top+41,144,35,mode,false,true,15)) {
                        if(send) game.CycleDispatch(); else game.ReverseHitch();
                        Save();
                    }
                    string info=send ? (game.DispatchAt==100 ? "Full loads or job finishes" : "Early loads forgo the 20% bonus") :
                        "Rover runs alongside the deck";
                    Text(x+248,top+40,305,36,info,15,Pale,false);
                } else Text(x+90,top+35,444,45,KitHelp[i],16,Soft,false,TextAnchor.UpperLeft,true);
                if(installed) {
                    if(Button(x+573,top+22,188,42,game.On(k) ? "Switch off" : "Switch on",false,true,17) && game.Switch(k)) Save();
                } else if(Button(x+573,top+22,188,42,$"Fit   {cost:N0} tokens",true,available && game.Cash>=cost,16) && game.Fit(k)) Save();
            }
            Box(x+30,y+434,732,1,Hair);
            Text(x+32,y+452,430,42,game.GoalKit>=0 ? $"Saving for {game.SavingsName}    ·    {Mathf.Max(0,game.SavingsTarget-game.Cash):N0} to go" : "Select a kit name to track its cost while you mow.",16,Pale,false);
            if(Button(x+573,y+452,188,42,"Back to shop",false,true,16)) Show(Page.Workshop);
        }
    }
}
