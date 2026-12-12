using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        // Use the live scene, including harvested geometry and moving equipment.
        // The overview temporarily borrows the main camera; no second render pass.
        float mapAngle,mapZoom,mapTilt,mapTargetZoom,mapTargetAngle;
        Vector3 mapCenter,dragStart;
        bool dragging,placed;
        Vector3 marker,clickStart;
        int lens;
        void OpenMap()
        {
            if(worldMap) return;
            lens=search==Search.Order ? 1 : search==Search.Loose ? 2 : search==Search.Crop ? 3 : 0;
            mapAngle=mapTargetAngle=-16;
            mapTargetZoom=mapZoom=1;
            mapTilt=61;
            mapCenter=new Vector3(0,1.45f,game.Length*.5f-2.55f);
            dragging=false;
        }
        void Zoom(float factor)
        {
            mapTargetZoom=Mathf.Clamp(mapTargetZoom*factor,.82f,5);
        }
        void ReadChart(float dt)
        {
            if(worldMap) return;
            float rotation=Input.GetKey(KeyCode.Q) ? -1 : Input.GetKey(KeyCode.E) ? 1 : 0;
            mapTargetAngle+=rotation*75*dt;
            if(Input.GetKeyDown(KeyCode.Home)) OpenMap();
            if(Input.GetKeyDown(KeyCode.Equals)) Zoom(1.35f);
            if(Input.GetKeyDown(KeyCode.Minus)) Zoom(1/1.35f);
            if(Input.GetKeyDown(KeyCode.Space)) Locate();
            float scroll=Input.mouseScrollDelta.y;
            if(Mathf.Abs(scroll)>.01f) Zoom(Mathf.Pow(1.15f,scroll));
            if(Input.touchCount==2)
            {
                Touch a=Input.GetTouch(0),b=Input.GetTouch(1);
                Vector2 difference=a.position-b.position;
                float before=(difference-a.deltaPosition+b.deltaPosition).magnitude;
                if(before>5) Zoom(difference.magnitude/before);
                dragging=false;
                return;
            }
            var mouse=Input.mousePosition;
            if(Input.GetMouseButtonDown(0) && mouse.x<Screen.width-305*scale && mouse.y>92*scale)
            { dragging=true; clickStart=dragStart=mouse; }
            if(dragging && Input.GetMouseButtonUp(0) && (mouse-clickStart).magnitude<7*scale) DropPin(mouse);
            if(!Input.GetMouseButton(0)) dragging=false;
            if(Input.GetMouseButton(1))
            {
                mapTargetAngle+=Input.GetAxisRaw("Mouse X")*3;
                mapTilt=Mathf.Clamp(mapTilt-Input.GetAxisRaw("Mouse Y")*2,48,83);
            }
            if(!dragging) return;
            Vector3 d=(dragStart-mouse)*(2*view.orthographicSize/Screen.height);
            dragStart=mouse;
            mapCenter+=Quaternion.Euler(0,mapAngle,0)*new Vector3(d.x,0,d.y/Mathf.Sin(mapTilt*Mathf.Deg2Rad));
            mapCenter.x=Mathf.Clamp(mapCenter.x,-game.Half-2,game.Half+2);
            mapCenter.z=Mathf.Clamp(mapCenter.z,-3,game.Length+3);
        }
        void DropPin(Vector3 mouse)
        {
            var ray=view.ScreenPointToRay(mouse);
            if(!new Plane(Vector3.up,0).Raycast(ray,out float distance)) return;
            Vector3 spot=ray.GetPoint(distance);
            if(!game.Coast.Walkable(spot.x,spot.z)) return;
            if(placed && (marker-spot).sqrMagnitude<1.8f) { placed=false; return; }
            marker=spot; placed=true; focusBed=-1; search=Search.Beacon;
        }
        void Locate()
        {
            mapCenter=new Vector3(game.X,1.3f,game.Z);
            mapTargetZoom=2.6f;
        }
        void MapCamera(float dt)
        {
            if(worldMap) { OceanCamera(); return; }
            float smooth=1-Mathf.Exp(-13*dt);
            mapAngle=Mathf.Lerp(mapAngle,mapTargetAngle,smooth);
            mapZoom=Mathf.Lerp(mapZoom,mapTargetZoom,smooth);
            float a=mapAngle*Mathf.Deg2Rad;
            float ca=Mathf.Abs(Mathf.Cos(a)), sa=Mathf.Abs(Mathf.Sin(a));
            float w=game.Half*2+17,l=game.Length+31;
            float depth=(ca*l+sa*w)*Mathf.Sin(mapTilt*Mathf.Deg2Rad)+6;
            float across=(sa*l+ca*w)/(view.aspect*.73f);
            float size=Mathf.Max(depth,across)*.555f/mapZoom;
            var transform=view.transform;
            transform.rotation=Quaternion.Euler(mapTilt,mapAngle,0);
            transform.position=mapCenter-transform.forward*(game.Length+59)+transform.right*(size*view.aspect*.218f);
            view.orthographicSize=size;
        }
        Vector2 Project(float x,float h,float z)
        {
            Vector3 point=view.WorldToScreenPoint(new Vector3(x,h,z));
            Rect safe=Screen.safeArea;
            return new Vector2(point.x-safe.x,safe.yMax-point.y)/scale;
        }
        void MapFlag(float x,float h,float z,string title,Color c)
        {
            var at=Project(x,h,z);
            if(at.x<28 || at.x>W-300 || at.y<22 || at.y>H-16) return;
            Box(at.x-1,at.y-18,2,18,White,1);
            Box(at.x-36,at.y-42,72,26,Panel,13);
            Mid(at.x-36,at.y-42,72,26,title,14,c);
        }
        void Chart()
        {

            if(worldMap) { OceanChart(); return; }
            float side=W-291, center=W*.39f;
            foreach(int i in game.Pins)
            {
                if(game.State(i)>=Bed.Packed) continue;
                var pos=Project(game.BedX(i),1.34f,game.BedZ(i));
                if(pos.x<10 || pos.x>side-10 || pos.y<10 || pos.y>H-10) continue;
                float r=10+Mathf.Sin(simClock*3)*.9f;
                Box(pos.x-r-2,pos.y-r-2,2*r+4,2*r+4,Panel,15);
                Box(pos.x-r,pos.y-r,2*r,2*r,Gold,14);
                Box(pos.x-6,pos.y-6,12,12,Ink,7);
                Box(pos.x-3,pos.y-3,6,6,Accent,4);
            }
            for(int j=0;j<3;j++) {
                if(game.Found(game.Port,j)) continue;
                int id=game.Coast.Stubs[j];
                var spot=Project(game.BedX(id),1.12f,game.BedZ(id));
                if(spot.x<10 || spot.x>side-14 || spot.y<10 || spot.y>H-10) continue;
                Box(spot.x-13,spot.y-9,26,18,Panel,4);
                Box(spot.x-11,spot.y-7,22,14,Lilac,3);
                Box(spot.x+3,spot.y-7,2,14,Panel);
            }
            if(placed) MapFlag(marker.x,.18f,marker.z,"Pin",Coral);
            if(focusBed>=0) MapFlag(game.BedX(focusBed),1.1f,game.BedZ(focusBed),"Target",Accent);
            MapFlag(0,1.6f,Coastline.Pier-2,"Boat",White);
            MapFlag(0,2.25f,game.LampZ,"Relay",Accent);
            MapFlag(Voyage.PressX,2,Voyage.PressZ,"Press",Gold);
            if(game.PostUp) MapFlag(game.PostX,1,game.PostZ,"Post",Gold);
            var p=Project(game.X,1.46f,game.Z);
            if(p.x<side)
            {
                Box(p.x-13,p.y-13,26,26,Ink,15);
                Box(p.x-11,p.y-11,22,22,White,12);
                Box(p.x-8,p.y-8,16,16,Red,9);
                float angle=(yaw-mapAngle)*Mathf.Deg2Rad;
                Vector2 arrow=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle)*Mathf.Sin(mapTilt*Mathf.Deg2Rad)).normalized;
                for(int i=0;i<5;i++)
                {
                    float radius=5-i*.78f;
                    Vector2 at=p+arrow*(11+i*2);
                    Box(at.x-radius,at.y-radius,2*radius,2*radius,White,radius);
                }
            }
            EdgeFade(-10,-8,355,196);
            FloatText(32,20,292,39,"Island map",26,White);
            FloatText(33,58,300,25,Route.Districts[game.Region]+"   /   "+(game.Leg+1)+" of 6",16,Accent);
            float sy=(H-630)*.5f;
            Sheet(side,sy,264,630);
            Text(side+21,sy+18,194,36,game.Title,game.Title.Length>13 ? 19:22,White);
            if(Close(side+215,sy+17)) { Show(Page.Field); return; }
            Text(side+22,sy+58,221,24,Route.JobNames[game.Leg],16,Accent);
            Box(side+21,sy+97,222,1,Hair);
            Text(side+22,sy+113,222,32,$"{100f*game.Cut/game.Count:0.0}% mown",20,Gold);
            Progress(side+22,sy+152,220,5,(float)game.Cut/game.Count,Gold);
            Text(side+22,sy+170,224,27,$"Lamp fuel   {game.Sold:N0} / {game.Goal:N0}",16,White);
            Text(side+22,sy+197,224,27,$"Contacts   {game.Contacts} / {game.Pins.Length}",16,White);
            string objective=game.Lit ? "Relay restored" : game.Ready ? "Switch on the relay" : game.NeedsType ? (game.Variety==1 ? "Local seed   " : "Gold grass   ")+game.SpecialtySold+" / "+game.Quota :
                !game.Equipped ? $"{Voyage.Modules[game.Shortfall]} rank {game.Required((Module)game.Shortfall)} required" : "Equipment ready";
            Text(side+22,sy+224,225,29,objective,15,Soft,false);
            Box(side+21,sy+270,222,1,Hair);
            // Match the key to the active terrain tint and keep the hollow
            // brass marker distinct from the solid yellow clipping highlight.
            Color tint=lens==1 ? Coral : lens==3 ? Accent : Gold;
            string legend=lens==1 ? "Order plot" : lens==3 ? game.Variety==2 ? "Gold grass" : "Local seed" : "Loose cuttings";
            for(int i=0;i<3;i++)
            {
                float y=sy+275+24*i;
                Box(side+23,y+7,12,12,i==0 ? Red : i==1 ? Gold : tint,6);
                if(i==1) Box(side+26,y+10,6,6,Ink,3);
                Text(side+46,y,195,28,i==0 ? "You" : i==1 ? "Brass contact" : legend,16,White,false);
            }
            int found=game.Stubs(game.Port);
            if(Button(side+21,sy+349,222,34,found==3 ? "Open ticket album" : $"Track tickets    {found} / 3",false,true,15)) {
                if(found==3) OpenLog(true);
                else { Follow(Search.Ticket); Show(Page.Field); }
            }
            if(Button(side+21,sy+389,94,36,"Find me",false,true,15)) Locate();
            if(Button(side+121,sy+389,122,36,"World map",true,true,15)) worldMap=true;

            if(Button(side+21,sy+437,222,38,focusBed>=0 ? "Stop tracking" : game.Cut-game.Loose>=game.Count ? "All collected" : "Track next patch",
                false,focusBed>=0 || game.Cut-game.Loose<game.Count,16)) { TrackPatch(); Show(Page.Field); }
            Box(side+21,sy+487,222,1,Hair);
            Text(side+22,sy+494,220,26,lens==1 ? $"Marked plot   ·   {game.OrderLeft:N0} needed" :
                lens==2 ? $"Loose clippings   ·   {game.Loose:N0}" : lens==3 ? $"{game.SpecialtyBag:N0} packed   ·   {Mathf.Max(0,game.Quota-game.SpecialtySold-game.SpecialtyBag):N0} to collect" : "Highlight on map",15,Soft);
            if(Button(side+20,sy+526,70,36,"Plot",lens==1,true,15)) lens=lens==1 ? 0 : 1;
            if(Button(side+96,sy+526,70,36,"Loose",lens==2,true,15)) lens=lens==2 ? 0 : 2;
            if(Button(side+172,sy+526,70,36,"Crop",lens==3,game.Variety>0,15)) lens=lens==3 ? 0 : 3;
            if(lens==1 && game.OrderLeft>0) {
                if(Button(side+20,sy+575,222,36,"Track order",false,true,16)) { Follow(Search.Order); Show(Page.Field); }
            } else if(lens==2) {
                if(Button(side+20,sy+575,222,36,"Find loose clippings",false,game.Loose>0,16)) { Follow(Search.Loose); Show(Page.Field); }
            } else if(lens==3) {
                if(Button(side+20,sy+575,222,36,game.NeedsType ? game.Variety==2 ? "Track gold grass" : "Track local seed" :
                    game.SpecialtySold<game.Quota ? "Deliver crop" : "Quota met",false,game.NeedsType,16)) { Follow(Search.Crop); Show(Page.Field); }
            } else if(Button(side+20,sy+575,222,36,"Harbor orders",false,true,16)) Orders(game.Port);
            float bx=center-157;
            Box(bx,H-77,314,53,Alpha(Night,.86f),27);
            if(MapKey(bx+7,42,"−")) Zoom(1/1.4f);
            if(MapKey(bx+52,42,"+")) Zoom(1.4f);
            Box(bx+101,H-62,1,24,Hair);
            if(MapKey(bx+111,42,"‹")) mapTargetAngle-=45;
            if(MapKey(bx+155,42,"›")) mapTargetAngle+=45;
            Box(bx+205,H-62,1,24,Hair);
            if(MapKey(bx+212,94,"Reset")) OpenMap();
            if(placed) {
                if(Button(28,H-72,178,42,"Clear pin",false,true,16)) placed=false;
            } else FloatText(29,H-66,304,32,useTouch ? "Tap to pin    ·    Pinch to zoom" : "Click to pin    ·    Drag to pan",15,White);
        }
        bool MapKey(float x,float width,string s)
        {
            if(Hover(x,H-72,width,43)) Box(x,H-72,width,43,Hair,22);
            Mid(x,H-73,width,43,s,s.Length==1 ? 25 : 16,White);
            return Hit(x,H-72,width,43);
        }
    }
}
