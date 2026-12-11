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
        int exhibit;
        float orbitAngle,orbitTilt,magnification;
        Vector2 orbitPoint;
        void Inspect()
        {
            exhibit=EquippedHead;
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
            if(Input.GetMouseButtonDown(0) && m.y>109*scale && m.y<Screen.height-114*scale)
            { orbitDrag=true; orbitPoint=m; }
            if(!Input.GetMouseButton(0)) orbitDrag=false;
            if(!orbitDrag) return;
            Vector2 delta=(m-orbitPoint)/Mathf.Max(.1f,scale);
            orbitPoint=m; orbitAngle-=delta.x*.35f;
            orbitTilt=Mathf.Clamp(orbitTilt+delta.y*.26f,6,76);
        }
        void Cycle(int delta) => exhibit=(exhibit+delta+DeckNames.Length)%DeckNames.Length;
        float StandSize => Mathf.Max(1.03f,Mathf.Sqrt(game.Radius*game.Radius+.85f));
        void ShowroomCamera()
        {
            var tr=view.transform;
            view.fieldOfView=36;
            tr.rotation=Quaternion.Euler(orbitTilt,orbitAngle,0);
            float distance=(2.10f+1.36f*StandSize)*magnification;
            tr.position=BenchOrigin+new Vector3(0,.45f,1.08f)-tr.forward*distance;
            table.localScale=new Vector3(StandSize,1,StandSize);
        }
        void Showroom()
        {
            float mid=W*.5f;
            Text(36,21,540,28,$"WORKSHOP    /    {exhibit+1:00} OF 10    /    "+(exhibit==EquippedHead ? "EQUIPPED" : "PREVIEW ONLY"),15,Accent);
            Text(35,52,440,50,DeckNames[exhibit],34,White);
            Text(37,106,600,26,Description[exhibit],17,Soft,false);
            if(Button(W-198,33,161,43,"Back to shop",false,true,17)) { Show(Page.Workshop); return; }
            Box(mid-217,H-83,434,61,Alpha(Deep,.89f),33);
            if(Button(mid-209,H-75,71,45,"‹")) Cycle(-1);
            if(Button(mid-127,H-75,154,45,testMotor ? "Stop motor" : "Run motor",true,true,16)) testMotor=!testMotor;
            if(Button(mid+38,H-75,88,45,"Reset",false,true,16)) { orbitAngle=142; orbitTilt=23; magnification=1; }
            if(Button(mid+137,H-75,71,45,"›")) Cycle(1);
            Text(36,H-63,300,30,useTouch ? "Drag to rotate" : "Drag to rotate    ·    Scroll to zoom",15,Soft);
        }
    }
}
