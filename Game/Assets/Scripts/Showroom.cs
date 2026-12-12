using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        static readonly string[] DeckNames={"Sickle bar","Spiral reel","Rotary mower","Brush vacuum",
            "Turf rake","Spiral feeder","Dock sweeper","Ripple reel","Thaw roller","Crown mulcher"};
        static readonly string[] Description={
            "Moving sections shear stems against the fixed fingers.",
            "Helical blades pass the bedknife and feed the catcher.",
            "Two covered spindles cut under the skirt. The top fan cools the drive.",
            "A bristle roller lifts loose clippings into the suction duct.",
            "Spring tines stand flattened growth up for the cutter.",
            "Opposing flights draw long stems into the center channel.",
            "A segmented brush lifts wet cuttings from the ground.",
            "The close-spaced reel handles fine flowering grass.",
            "Short, stiff bristles lift matted growth from cold ground.",
            "A return baffle keeps stems under the deck for a second cut."
        };
        static readonly Vector3 BenchOrigin=new Vector3(0,145,0);
        Transform table;
        bool testMotor,orbitDrag;
        int exhibit,paintPreview,shownPaint=-1;
        static readonly Color[] Paints={RGB("117b79"),RGB("c43b27"),RGB("355aad"),RGB("6b7835"),
            RGB("83356d"),RGB("b3662d"),RGB("dedcd4"),RGB("f2a91f")};
        float orbitAngle,orbitTilt,magnification;
        Vector2 orbitPoint;
        void Inspect()
        {
            exhibit=EquippedHead; paintPreview=game.Finish;
            testMotor=true;
            orbitTilt=23; orbitAngle=142; magnification=1; orbitDrag=false;
            Show(Page.Inspect);
        }
        void Orbit(float dt)
        {
            if(Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.Tab)) { Show(Page.Workshop); return; }
            if(Input.GetKeyDown(KeyCode.RightArrow)) Cycle(1);
            if(Input.GetKeyDown(KeyCode.LeftArrow)) Cycle(-1);
            if(Input.GetKeyDown(KeyCode.Space)) testMotor=!testMotor;
            magnification=Mathf.Clamp(magnification-Input.mouseScrollDelta.y*.08f,.58f,1.25f);
            Vector2 m=Input.mousePosition;
            if(Input.touchCount==2)
            {
                Touch a=Input.GetTouch(0),b=Input.GetTouch(1);
                float after=(a.position-b.position).magnitude;
                float before=(a.position-b.position-a.deltaPosition+b.deltaPosition).magnitude;
                if(before>8 && after>8) magnification=Mathf.Clamp(magnification*before/after,.58f,1.25f);
                orbitDrag=false; return;
            }
            if(Input.GetMouseButtonDown(0) && m.y>109*scale && m.y<Screen.height-114*scale &&
                (m.x>347*scale || m.y<Screen.height-265*scale))
            { orbitDrag=true; orbitPoint=m; }
            if(!Input.GetMouseButton(0)) orbitDrag=false;
            if(!orbitDrag) return;
            Vector2 delta=(m-orbitPoint)/Mathf.Max(.1f,scale);
            orbitPoint=m; orbitAngle-=delta.x*.35f;
            orbitTilt=Mathf.Clamp(orbitTilt+delta.y*.26f,6,76);
        }
        void Cycle(int delta) => exhibit=(exhibit+delta+DeckNames.Length)%DeckNames.Length;
        float StandSize => Mathf.Max(1.03f,Mathf.Sqrt(game.Radius*game.Radius+.85f)+(game.On(Voyage.Kit.Skirts) ? .68f : 0));
        void ShowroomCamera()
        {
            var tr=view.transform;
            view.fieldOfView=36;
            tr.rotation=Quaternion.Euler(orbitTilt,orbitAngle,0);
            float distance=(2.10f+1.36f*StandSize)*magnification;
            tr.position=BenchOrigin+new Vector3(0,.45f,1.08f)-tr.forward*distance;
            table.localScale=new Vector3(StandSize,1,StandSize);
        }
        void PaintPanel()
        {
            Box(24,153,356,129,Alpha(Deep,.87f),14);
            Text(38,160,159,29,Voyage.Finishes[paintPreview],17,White);
            Text(223,161,141,27,game.Sweeps==1 ? "1 clean sweep" : $"{game.Sweeps} clean sweeps",14,Accent,true,TextAnchor.MiddleRight);
            for(int i=0;i<Paints.Length;i++)
            {
                float x=36+41*i;
                if(paintPreview==i || Hover(x,190,40,44)) Box(x+1,192,38,38,White,19);
                Box(x+4,195,32,32,Night,16);
                Box(x+6,197,28,28,Paints[i],14);
                if(game.Finish==i) Box(x+16,207,8,8,White,4);
                if(Hit(x,190,40,44)) paintPreview=i;
            }
            int required=Voyage.SweepGoals[paintPreview];
            if(required>game.Sweeps) Text(39,238,290,33,"Preview    ·    Clear "+required+(required==1 ? " entire island" : " entire islands"),15,Gold);
            else if(paintPreview==game.Finish) Text(39,238,290,33,"Applied    ·    Deliver every patch to earn paint",13,Soft);
            else if(Button(39,237,150,35,"Apply paint",true,true,15) && game.Paint(paintPreview)) Save();
        }
        void Showroom()
        {
            float mid=W*.5f;
            Text(36,21,540,28,$"WORKSHOP    /    {exhibit+1:00} OF 10    /    "+(exhibit==EquippedHead ? "EQUIPPED" : "PREVIEW ONLY"),15,Accent);
            Text(35,52,440,50,DeckNames[exhibit],34,White);
            Text(37,106,600,26,Description[exhibit],17,Soft,false);
            PaintPanel();
            if(Button(W-198,33,161,43,"Back to shop",false,true,17)) { Show(Page.Workshop); return; }
            Box(mid-217,H-83,434,61,Alpha(Deep,.89f),33);
            if(Button(mid-209,H-75,71,45,"‹")) Cycle(-1);
            if(Button(mid-127,H-75,154,45,testMotor ? "Stop motor" : "Run motor",true,true,16)) testMotor=!testMotor;
            if(Button(mid+38,H-75,88,45,"Reset",false,true,16)) { orbitAngle=142; orbitTilt=23; magnification=1; }
            if(Button(mid+137,H-75,71,45,"›")) Cycle(1);
            Text(36,H-63,300,30,useTouch ? "Drag to rotate    ·    Pinch to zoom" : "Drag to rotate    ·    Scroll to zoom",15,Soft);
        }
    }
}
