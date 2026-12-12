using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        // The machine shares the scene's depth buffer, sun and ground plane.
        // The player's eyes can look around independently of the cutting edge.
        static readonly string[] Attachments={"deckComb","deckReel","deckCrown","deckVac",
            "deckRake","deckAuger","deckMagnet","deckPrism","deckJet","deckStar"};
        static readonly int[] SpecialIDs={4,5,4,7,6,8,5,7,9};
        static readonly int[] Speeds={480,103,184,134,89,107,119,135,116,167};
        int previewHead=-1,headID=-1;
        Transform rig,grips,gloves,fan,fillStrip,needle,dual,triple;
        readonly Transform[] tires=new Transform[2], skirts=new Transform[2];
        readonly Section[] sections=new Section[3];
        float wheelTravel,turnTravel,bladePhase,motor,fillLevel;
        Vector3 drivePosition;
        float driveYaw;
        static readonly Vector3 KnifePivot=new Vector3(0,-.109f,.382f);
        static readonly Vector3 FanPivot=new Vector3(0,.099f,.370f);
        static readonly Vector3 ReelPivot=new Vector3(0,-.015f,.400f);

        static Transform Part(Transform root,string id,Vector3 point) => Place(root,id,point,1,0,Machine);
        sealed class Section
        {
            public readonly Transform Root;
            readonly Transform casing,drive,roller,left,right,rotor1,rotor2;
            readonly MeshFilter metal,shaft;
            public Section(Transform frame)
            {
                Root=new GameObject("Cutting unit").transform;
                Root.SetParent(frame,false);
                casing=Part(Root,Attachments[0],Vector3.zero);
                drive=Part(Root,Attachments[0]+"Motion",KnifePivot);
                metal=casing.GetComponent<MeshFilter>(); shaft=drive.GetComponent<MeshFilter>();
                roller=Part(Root,"deckRoller",new Vector3(0,-.111f,.109f));
                left=Part(Root,"deckWheel",new Vector3(-.564f,-.054f,.174f));
                right=Part(Root,"deckWheel",new Vector3(.564f,-.054f,.174f));
                rotor1=Part(Root,"deckBlade",new Vector3(-.242f,-.101f,.370f));
                rotor2=Part(Root,"deckBlade",new Vector3(.242f,-.101f,.370f));
            }
            public void Fit(int id)
            {
                string model=Attachments[id];
                metal.sharedMesh=Get(model); shaft.sharedMesh=Get(model+"Motion");
                bool rotary=id==2 || id==9;
                roller.gameObject.SetActive(!rotary && id!=0);
                rotor1.gameObject.SetActive(rotary); rotor2.gameObject.SetActive(rotary);
                drive.localPosition=rotary ? FanPivot : id==0 ? KnifePivot : ReelPivot;
                drive.localRotation=Quaternion.identity;
            }
            public void Turn(int id,float degrees,float power,float travel,float turn)
            {
                float d=travel-turn*Root.localPosition.x;
                float spread=turn*Root.localScale.x*.564f;
                left.localRotation=Quaternion.Euler((d+spread)*Mathf.Rad2Deg/.116f,0,0);
                right.localRotation=Quaternion.Euler((d-spread)*Mathf.Rad2Deg/.116f,0,0);
                if(id==0) drive.localPosition=KnifePivot+Vector3.right*(.029f*power*Mathf.Sin(degrees*Mathf.Deg2Rad));
                else if(id==2 || id==9)
                {
                    drive.localRotation=rotor1.localRotation=Quaternion.Euler(0,degrees,0);
                    rotor2.localRotation=Quaternion.Euler(0,-degrees,0);
                }
                else
                {
                    drive.localRotation=Quaternion.Euler(degrees,0,0);
                    roller.localRotation=Quaternion.Euler(d*Mathf.Rad2Deg/.059f,0,0);
                }
            }
        }

        void AssembleRig()
        {
            rig=Part(null,"mower",Vector3.zero);
            grips=Part(rig,"controls",Vector3.zero);
            gloves=Part(grips,"hands",Vector3.zero);
            AssembleKeeper();
            table=Place(null,"serviceBay",BenchOrigin+Vector3.forward*1.08f);
            table.gameObject.SetActive(false);
            needle=Part(grips,"bagneedle",new Vector3(.304f,1.11f,.512f));
            fan=Part(rig,"mowerFan",new Vector3(0,.386f,.965f));
            fillStrip=Part(rig,"mowerFill",new Vector3(-.128f,.438f,.708f));
            for(int i=0;i<2;i++) tires[i]=Part(rig,"mowerWheel",new Vector3(i==0 ? -.311f:.311f,.145f,.814f));
            for(int i=0;i<2;i++) skirts[i]=Part(rig,"pickupSkirt",Vector3.zero);
            dual=Part(rig,"dualCarrier",Vector3.zero);
            triple=Part(rig,"tripleCarrier",Vector3.zero);
            for(int i=0;i<3;i++) sections[i]=new Section(rig);
            rig.gameObject.SetActive(false);
        }
        int EquippedHead => game.Special ? SpecialIDs[game.Region] :
            game.Level(Module.Head)>=3 ? 2 : game.Level(Module.Head)>=1 ? 1 : 0;
        bool MowerClear(Vector3 forward)
        {
            Vector3 deck=new Vector3(game.X,0,game.Z)+forward*Voyage.DeckCenter;
            if(game.NearDock || !game.Coast.Walkable(deck.x,deck.z)) return false;
            if(game.PostUp && (deck-new Vector3(game.PostX,0,game.PostZ)).sqrMagnitude<1.26f) return false;
            if(game.AtOrders && (deck-new Vector3(Voyage.BoardX,0,Voyage.BoardZ)).sqrMagnitude<1.16f) return false;
            if(game.NearPress && (deck-new Vector3(Voyage.PressX,0,Voyage.PressZ)).sqrMagnitude<1.45f) return false;
            return !game.NearLight || (deck-new Vector3(0,0,game.LampZ)).sqrMagnitude>=.65f;
        }
        void AnimateRig(float dt)
        {
            bool inspect=page==Page.Inspect;
            int paint=inspect ? paintPreview : game.Finish;
            if(paint!=shownPaint)
            {
                Machine.SetColor("_Paint",paint==0 ? Color.clear : Paints[paint]);
                shownPaint=paint;
            }
            bool chart=page==Page.Chart;
            bool show=!game.Afloat && page!=Page.Boatyard && page!=Page.Title && page!=Page.Reset && page!=Page.Replant && page!=Page.Arrival &&
                !(chart && worldMap) && !game.NearDock;
            Quaternion direction=Quaternion.Euler(0,yaw,0);
            Vector3 forward=direction*Vector3.forward,basePoint=new Vector3(game.X,0,game.Z);
            show=show && MowerClear(forward);
            Shader.SetGlobalVector("_Drive",new Vector4(game.X,game.Z,forward.x,forward.z));
            Shader.SetGlobalVector("_Mower",new Vector4(show && !chart ? game.Radius : 0,trim ? 1:0,pull || game.AutoBag && trim ? 1:0,
                pace && Playing && !quiet ? 1 : 0));
            show|=inspect;
            if(rig.gameObject.activeSelf!=show) rig.gameObject.SetActive(show);
            // Keep the dial current while parked, including during an unload.
            fillLevel=Mathf.Lerp(fillLevel,(float)game.Bag/game.Capacity,1-Mathf.Exp(-dt*12));
            needle.localRotation=Quaternion.Euler(35,25,0)*Quaternion.AngleAxis(Mathf.Lerp(118,-118,fillLevel),Vector3.forward);
            fillStrip.gameObject.SetActive(fillLevel>.003f);
            fillStrip.localScale=new Vector3(fillLevel,1,1);
            if(!show) {drivePosition=basePoint; driveYaw=yaw; return;}
            grips.gameObject.SetActive(true); gloves.gameObject.SetActive(!inspect && !chart);
            if(inspect) {basePoint=BenchOrigin; direction=Quaternion.identity;}
            rig.SetPositionAndRotation(basePoint,direction);
            Walk(dt,basePoint-drivePosition,lift>.38f && !chart && !inspect);
            int id=inspect ? exhibit : pull && !trim ? 3 : EquippedHead;
            if(survey && previewHead>=0) id=previewHead;
            int units=game.Decks;
            float scale=game.Radius*2/(1.20f*units);
            dual.gameObject.SetActive(units==2); triple.gameObject.SetActive(units==3);
            dual.localScale=triple.localScale=new Vector3(scale,1,1);
            if(!inspect)
            {
                wheelTravel+=Vector3.Dot(basePoint-drivePosition,forward);
                turnTravel+=Mathf.DeltaAngle(driveYaw,yaw)*Mathf.Deg2Rad;
                drivePosition=basePoint; driveYaw=yaw;
            }
            motor=Mathf.MoveTowards(motor,(inspect ? testMotor : (trim || pull) && Playing) ? 1 : 0,dt*6);
            bladePhase=Mathf.Repeat(bladePhase+dt*motor*Speeds[id]*6,360);
            for(int i=0;i<sections.Length;i++)
            {
                var unit=sections[i];
                if(id!=headID) unit.Fit(id);
                unit.Root.gameObject.SetActive(i<units);
                if(i>=units) continue;
                unit.Root.localPosition=new Vector3((i-(units-1)*.5f)*1.2f*scale,.17f,1.20f);
                unit.Root.localScale=new Vector3(scale,1,1);
                unit.Turn(id,bladePhase,motor,wheelTravel,turnTravel);
            }
            headID=id;
            for(int i=0;i<2;i++)
            {
                float side=i==0 ? -1 : 1;
                var skirt=skirts[i];
                skirt.gameObject.SetActive(game.On(Voyage.Kit.Skirts));
                skirt.localScale=new Vector3(side,1,1);
                skirt.localPosition=new Vector3(side*(game.Radius-.027f),.161f,1.54f);
                float roll=wheelTravel-turnTravel*tires[i].localPosition.x;
                tires[i].localRotation=Quaternion.Euler(roll*Mathf.Rad2Deg/.145f,0,0);
            }
            fan.Rotate(0,motor*dt*1470,0,Space.Self);
        }
    }
}
