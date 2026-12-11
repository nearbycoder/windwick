using UnityEngine;
using System;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame : MonoBehaviour
    {
        enum Page { Title, Field, Workshop, Chart, Pause, Reset, Arrival }
        const string Slot="windwick.v1";
        Voyage game;
        Harbor harbor;
        Archipelago sea;
        Camera view, hand;
        Transform rig, head;
        Page page;
        bool hasJourney, eco, steady, captured, useTouch, survey;
        bool trim, pull, sendAction, useAction, suppress, moving;
        int headID=-1;
        float pitch, yaw, accumulator, simClock, step, motor, spin, saveClock, noticeTime;
        float sensitivity, toastFlash;
        string notice="";
        Vector3 velocity;
        float Reach => Mathf.Clamp(1.55f/Mathf.Tan(Mathf.Max(3,pitch)*Mathf.Deg2Rad),.28f,1.48f);
        bool Playing => page==Page.Field;
        bool Pointer => !useTouch && Playing && !survey;
        static readonly string[] Attachments={"comb","reel","crown","turbine","rake","auger","magnet","prism","jet","star"};
        static readonly int[] SpecialIDs={4,5,4,7,6,8,5,7,9};
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch() => new GameObject("Windwick").AddComponent<WindwickGame>();

        void Awake()
        {
            survey=Array.IndexOf(Environment.GetCommandLineArgs(),"-windwickSurvey")>=0;
            useTouch=Application.isMobilePlatform || (Input.touchSupported && !Input.mousePresent);
            eco=PlayerPrefs.GetInt("light",useTouch ? 1:0)!=0;
            steady=PlayerPrefs.GetInt("steady",0)!=0;
            sensitivity=PlayerPrefs.GetFloat("look",1);
            Application.targetFrameRate=useTouch ? 60 : 120;
            Application.runInBackground=survey;
            QualitySettings.vSyncCount=0;
            QualitySettings.shadowDistance=46;
            QualitySettings.shadowCascades=2;
            QualitySettings.shadowResolution=ShadowResolution.High;
            QualitySettings.antiAliasing=eco ? 0 : 4;
            Models.Import();
            InitArt();
            view=new GameObject("Island camera").AddComponent<Camera>();
            view.tag="MainCamera";
            view.nearClipPlane=.052f; view.farClipPlane=265; view.fieldOfView=67;
            view.cullingMask=~(1<<8);
            hand=new GameObject("Tool camera").AddComponent<Camera>();
            hand.transform.SetParent(view.transform,false);
            hand.clearFlags=CameraClearFlags.Depth; hand.cullingMask=1<<8;
            hand.nearClipPlane=.04f; hand.farClipPlane=4; hand.depth=2; hand.fieldOfView=62;
            rig=Place(hand.transform,"rig",Vector3.zero,1,0,Enamel,false);
            AssembleRig();
            sea=new Archipelago();
            var saved=survey ? null : Voyage.Load(PlayerPrefs.GetString(Slot,""));
            if(saved==null && !survey) saved=Voyage.Load(PlayerPrefs.GetString(Slot+".backup",""));
            hasJourney=saved!=null;
            game=saved??new Voyage();
            LoadPort();
            Show(Page.Title);
            PositionCamera(0);
            if(survey) StartCoroutine(Survey());
        }

        void LoadPort()
        {
            harbor?.Release();
            harbor=new Harbor(game,eco);
            sea.Anchor(game); guide=null;
            game.Notice=Notify;
            yaw=game.Heading; pitch=17;
            accumulator=0; velocity=Vector3.zero;
            motor=step=noticeTime=0;

        }
        void Show(Page next)
        {
            page=next; captured=Pointer;
            Cursor.lockState=captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=!captured;
            hand.enabled=page!=Page.Title && page!=Page.Arrival && page!=Page.Reset;
            suppress=true;
            useAction=sendAction=false;
            fingerMove=fingerAim=-1; pad=Vector2.zero;
            bool map=next==Page.Chart;
            hand.enabled &= !map && !game.Afloat;
            view.orthographic=map;
            view.cullingMask=map ? ~((1<<8)|(1<<9)) : ~(1<<8);
            Shader.SetGlobalFloat("_Overview",map ? 1 : 0);
            QualitySettings.shadowDistance=map ? 210 : 46;
            if(map) { worldMap=game.Afloat; OpenMap(); }
            view.farClipPlane=map ? 3000 : 340;
            if(next==Page.Pause || next==Page.Arrival) Save();
        }
        void Save()
        {
            if(survey || !hasJourney) return;
            string old=PlayerPrefs.GetString(Slot,"");
            string data=game.Save();
            // Keep space for browser settings even on a fully charted voyage.
            // The live save always has priority over the rollback copy.
            if(data.Length+old.Length>950000) PlayerPrefs.DeleteKey(Slot+".backup");
            else if(old!="" && Voyage.Load(old)!=null) PlayerPrefs.SetString(Slot+".backup",old);
            PlayerPrefs.SetString(Slot,data);
            PlayerPrefs.SetInt("light",eco?1:0);
            PlayerPrefs.SetInt("steady",steady?1:0);
            PlayerPrefs.SetFloat("look",sensitivity);
            PlayerPrefs.Save(); saveClock=0;
        }
        void OnApplicationPause(bool paused) { if(paused && Playing && !survey) Show(Page.Pause); }
        void OnApplicationFocus(bool focused) { if(!focused && Playing && !survey) Show(Page.Pause); }
        void OnApplicationQuit() => Save();
        void Notify(string msg) { notice=msg; noticeTime=1.85f; toastFlash=.26f; }
        void StartVoyage()
        {
            hasJourney=true;
            Show(game.Won ? Page.Arrival : Page.Field);
            Save();
        }
        void NewSeason()
        {
            if(!game.NewSeason()) return;
            LoadPort(); Show(Page.Field); Save();
        }

        void Update()
        {
            float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
            simClock+=dt;
            if(!survey) ReadInput(dt);
            if(Playing && !survey)
            {
                Vector2 axes=useTouch ? pad : new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
                Vector3 dir=Quaternion.Euler(0,yaw,0)*new Vector3(axes.x,0,axes.y);
                moving=dir.sqrMagnitude>.04f;
                accumulator+=dt;
                while(accumulator>=Voyage.Tick && Playing)
                {
                    accumulator-=Voyage.Tick;
                    if(game.Afloat)
                    {
                        game.Helm(axes.x,axes.y,Input.GetKey(KeyCode.LeftShift) || useTouch && axes.y>.85f);
                        continue;
                    }
                    bool lit=game.Lit;
                    velocity=Vector3.MoveTowards(velocity,dir,Voyage.Tick*13);
                    game.Step(new Controls{X=velocity.x,Z=velocity.z,Heading=yaw,Reach=Reach,Trim=trim,Pull=pull,
                        Run=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || (useTouch && axes.magnitude>.89f),
                        Interact=useAction,Send=sendAction});
                    useAction=sendAction=false;
                    if(!lit && game.Lit) Show(Page.Arrival);
                }
                saveClock+=dt;
                if(saveClock>=12) Save();
            }
            if(Playing) { noticeTime-=dt; toastFlash-=dt; }
            else { trim=pull=moving=false; }
            PositionCamera(dt);
            bool world=page==Page.Chart && worldMap;
            Shader.SetGlobalFloat("_Atlas",world ? 1 : 0);
            sea.Draw(simClock,page==Page.Chart,world);
            Vector3 nozzle=hand.enabled ? view.ViewportToWorldPoint(hand.WorldToViewportPoint(Intake)) : rig.position;
            harbor.Animate(simClock,dt,view,nozzle,world);
        }
        void ReadInput(float dt)
        {
            if(page==Page.Title && Input.GetKeyDown(KeyCode.Return)) { StartVoyage(); return; }
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(Playing) Show(Page.Pause);
                else if(page==Page.Pause || page==Page.Chart || page==Page.Workshop) Show(Page.Field);
                else if(page==Page.Reset) Show(Page.Title);
                return;
            }
            if((Playing || page==Page.Workshop) && (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.B)))
            { Show(Playing ? Page.Workshop : Page.Field); return; }
            if((Playing || page==Page.Chart) && Input.GetKeyDown(KeyCode.M))
            { Show(Playing ? Page.Chart : Page.Field); return; }
            if(page==Page.Chart) { ReadChart(dt); return; }
            if(!Playing) return;
            if(useTouch) { TouchInput(); return; }
            if(Input.GetKeyDown(KeyCode.H)) quiet=!quiet;
            #if UNITY_WEBGL && !UNITY_EDITOR
            if(Cursor.lockState!=CursorLockMode.Locked && Input.GetMouseButtonDown(0))
                Cursor.lockState=CursorLockMode.Locked;
            #else
            if(Cursor.lockState!=CursorLockMode.Locked && !suppress && captured)
            { Show(Page.Pause); return; }
            #endif
            if(game.Afloat)
            {
                if(Input.GetKeyDown(KeyCode.E)) DockAction();
                return;
            }
            if(!suppress)
            {
                yaw+=Input.GetAxisRaw("Mouse X")*sensitivity*2.08f;
                pitch-=Input.GetAxisRaw("Mouse Y")*sensitivity*2.08f;
                if(Input.GetKey(KeyCode.LeftArrow)) yaw-=125*dt;
                if(Input.GetKey(KeyCode.RightArrow)) yaw+=125*dt;
                if(Input.GetKey(KeyCode.UpArrow)) pitch-=92*dt;
                if(Input.GetKey(KeyCode.DownArrow)) pitch+=92*dt;
            }
            pitch=Mathf.Clamp(pitch,-70,79);
            if(suppress && !Input.GetMouseButton(0) && !Input.GetMouseButton(1)) suppress=false;
            trim=!suppress && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space));
            pull=!suppress && (Input.GetMouseButton(1) || Input.GetKey(KeyCode.F));
            if(Input.GetKeyDown(KeyCode.E))
            {
                if(game.NearDock) DockAction();
                else if(game.NearPress) Show(Page.Workshop);
                else if(game.NearLight) useAction=true;
                else Notify(game.Ready ? "Find the relay by the lighthouse" : "Walk up to the press to sell");
            }
            if(Input.GetKeyDown(KeyCode.R)) SwitchAttachment();
            if(Input.GetKeyDown(KeyCode.G)) FieldPost();
            if(Input.GetKeyDown(KeyCode.Q))
            {
                if(game.Level(Module.Bee)<2) Notify("Fit the Bee courier at the workshop");
                else if(game.Bag==0) Notify("Your satchel is empty");
                else sendAction=true;
            }
        }

        void SwitchAttachment()
        {
            if(game.Port==0) { Notify("Special tools arrive at Thistle Sound"); return; }
            game.ChangeTool();
            Notify(game.Special ? Route.Specialty[game.Region]+"    /    One-pass reeds" : "Wide cutter fitted");
        }
        void FieldPost()
        {
            if(game.Level(Module.Dynamo)<2) { Notify("Upgrade Dynamo to rank 2 first"); return; }
            game.PlacePost(); Notify("Field press deployed");
        }
        void PositionCamera(float dt)
        {
            if(page==Page.Chart) { MapCamera(dt); return; }
            var tr=view.transform;
            if(page==Page.Title || page==Page.Reset)
            {
                float w=game.Half, l=game.Length;
                tr.position=new Vector3(-w*.32f,3.85f+.10f*Mathf.Sin(simClock*.42f),.035f*l);
                tr.LookAt(new Vector3(-w*.21f,4.21f,l+.3f));
                view.fieldOfView=54;
                return;
            }
            if(page==Page.Arrival)
            {
                tr.position=new Vector3(-5,2.7f,game.Length-8);
                tr.LookAt(new Vector3(-2,5.4f,game.Length+8));
                view.fieldOfView=58;
                return;
            }
            if(game.Afloat) { ChaseBoat(dt); return; }
            view.fieldOfView=Mathf.Lerp(67,steady ? 67 : game.Gust>0 ? 71:67,.85f);
            if(moving) step+=dt*9.8f;
            float bob=steady ? 0 : Mathf.Sin(step)*.021f;
            tr.position=new Vector3(game.X,1.54f+bob,game.Z);
            tr.rotation=Quaternion.Euler(pitch,yaw,0);
            AnimateRig(dt,bob);
        }
    }
}
