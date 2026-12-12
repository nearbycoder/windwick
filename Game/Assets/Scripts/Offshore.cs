using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class Archipelago
    {
        readonly Transform mail;
        readonly Transform[] pod=new Transform[3], spray=new Transform[3];
        double nextLeap;
        long diveStart;
        internal bool Breaching => game.Ticks-diveStart>=37 && game.Ticks-diveStart<=53;
        Vector3 surface;
        Quaternion along;
        int side;
        public static readonly Color32[] HullColors={
            RGB("fb7731"),RGB("327aca"),RGB("aa3640"),RGB("009575"),
            RGB("f8b829"),RGB("9965c2"),RGB("f3eee0"),RGB("243456")};
        int currentHull=0;
        Mesh hull;
        Color32[] original,coats;
        void Paint(int finish)
        {
            if(currentHull==finish) return;
            if(!hull) {
                hull=launch.GetComponent<MeshFilter>().mesh;
                original=hull.colors32;
                coats=(Color32[])original.Clone();
            }
            currentHull=finish;
            // Only the launch's enamel changes. Keep the cabin glazing,
            // first-aid box, safety rails and signal pennants legible.
            for(int i=0;i<original.Length;i++) {
                var c=original[i];
                if(c.r==251 && c.g==119 && c.b==49 || c.r==11 && c.g==162 && c.b==154)
                    coats[i]=finish==0 ? c : HullColors[finish];
            }
            hull.colors32=coats;
        }
        // Pick an open-water crossing ahead of the boat. Keep the animals
        // anchored in the world if the player brakes or changes heading.
        void Porpoises(bool hide)
        {
            hide|=!game.Afloat;
            if(!hide && game.Speed>8 && game.Metres>=nextLeap && game.Ticks-diveStart>135) {
                nextLeap=game.Metres+28;
                var bearing=Quaternion.Euler(0,game.Course,0);
                int flank=side%2==0 ? 1 : -1;
                var centre=new Vector3(game.BoatX,0,game.BoatZ)+bearing*new Vector3(flank*6,0,game.Speed*.88f+7);
                if(Voyage.Navigable(centre.x,centre.z,11)) {
                    nextLeap=game.Metres+241; diveStart=game.Ticks; side++;
                    surface=At(centre.x,centre.z);
                    along=bearing*Quaternion.Euler(0,flank*42,0);
                }
            }
            for(int i=0;i<3;i++) {
                float t=(game.Ticks-diveStart)*Voyage.Tick-i*.205f;
                bool visible=!hide && t>=0 && t<1.5f;
                var animal=pod[i];
                if(animal.gameObject.activeSelf!=visible) animal.gameObject.SetActive(visible);
                float wave=t<.96f ? t-.18f : t-1.22f;
                bool ripple=!hide && wave>=0 && wave<.57f;
                if(spray[i].gameObject.activeSelf!=ripple) spray[i].gameObject.SetActive(ripple);
                if(!visible && !ripple) continue;
                var point=surface+along*new Vector3((side%2==1 ? 1 : -1)*i*1.45f,0,-1.3f*i);
                if(visible) {
                    float u=t-.71f;
                    animal.position=point+along*new Vector3(0,1.32f-4.905f*u*u,6.6f*u);
                    animal.rotation=along*Quaternion.Euler(Mathf.Atan2(9.81f*u,6.6f)*Mathf.Rad2Deg,0,6-i*7);
                }
                if(ripple) {
                    spray[i].position=point+along*Vector3.forward*(t<.96f ? -3.39f : 3.39f)+Vector3.up*(.03f-wave*.13f);
                    float radius=.39f+wave*2;
                    spray[i].localScale=new Vector3(radius,1-wave*1.66f,radius);
                }
            }
        }
    }

    public sealed partial class WindwickGame
    {
        void SlipCamera()
        {
            var tr=view.transform;
            float angle=(game.Afloat ? game.Course : 180)+116+(steady ? 0 : 13*Mathf.Sin(simClock*.43f));
            view.fieldOfView=40;
            tr.rotation=Quaternion.Euler(17,angle,0);
            tr.position=sea.Boat+Vector3.up*.73f-tr.forward*7.4f;
        }
        void Boatyard()
        {
            float x=(W-874)*.5f,y=H-141;
            EdgeFade(-15,-10,630,175);
            FloatText(31,18,390,48,"Boatyard",30,White);
            FloatText(32,67,410,32,$"{game.Tickets} complete tickets    /    {game.Shipments} deliveries",17,Accent);
            if(Button(W-231,30,202,44,"Back to album",false,true,17)) Show(Page.Log);
            Sheet(x,y,874,112);
            Text(x+27,y+17,198,40,Voyage.HullNames[hullPreview],22,White);
            int cost=Voyage.TicketGoals[hullPreview];
            bool can=game.Tickets>=cost,active=game.Hull==hullPreview;
            Text(x+28,y+57,192,34,active ? "Current paint" : can ? "Ready to apply" : $"{cost} tickets needed",16,can ? Accent : Soft);
            for(int i=0;i<8;i++) {
                float left=x+225+55*i;
                if(hullPreview==i || Hover(left,y+26,52,60)) Box(left+1,y+30,50,50,White,25);
                Box(left+4,y+33,44,44,Ink,22);
                Box(left+7,y+36,38,38,Archipelago.HullColors[i],19);
                if(game.Tickets<Voyage.TicketGoals[i]) {
                    Box(left+14,y+43,24,24,Panel,12);
                    Mid(left+14,y+43,24,24,Voyage.TicketGoals[i].ToString(),13,White);
                }
                if(Hit(left,y+26,52,60)) hullPreview=i;
            }
            if(Button(x+682,y+33,166,47,active ? "Applied" : can ? "Apply paint" : "Locked",true,!active && can,17)
                && game.PaintBoat(hullPreview)) Save();
        }
    }
}
