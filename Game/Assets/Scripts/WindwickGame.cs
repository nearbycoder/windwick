using UnityEngine;
using System;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame : MonoBehaviour
    {
        enum Page { Title, Field, Workshop, Bagging, Inspect, Chart, Pause, Reset, Arrival }
        const string Slot="windwick.v1";
        Voyage game;
        Harbor harbor;
        Archipelago sea;
        Camera view;
        Page page;
        bool hasJourney, eco, steady, captured, useTouch, survey;
        bool raised, pace, tapTools, recovered;
        string lastSave="";
        int focusBed=-1;
        float lift;
        bool trim, pull, sendAction, useAction, suppress, moving;
        float pitch, yaw, accumulator, simClock, step, saveClock, noticeTime;
        float sensitivity, toastFlash;
        string notice="";
        Vector3 velocity;
        bool Playing => page==Page.Field;
        bool Pointer => !useTouch && Playing && !survey;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch() => new GameObject("Windwick").AddComponent<WindwickGame>();

        void Awake()
        {
            survey=Array.IndexOf(Environment.GetCommandLineArgs(),"-windwickSurvey")>=0;
            useTouch=Application.isMobilePlatform || (Input.touchSupported && !Input.mousePresent);
            eco=PlayerPrefs.GetInt("light",useTouch ? 1:0)!=0;
            steady=PlayerPrefs.GetInt("steady",0)!=0;
            pace=!survey && PlayerPrefs.GetInt("pace",0)!=0;
            tapTools=!survey && PlayerPrefs.GetInt("tapTools",0)!=0;
            raised=!survey && PlayerPrefs.GetInt("deckView",0)!=0;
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
            AssembleRig();
            sea=new Archipelago();
            lastSave=survey ? "" : PlayerPrefs.GetString(Slot,"");
            var saved=Voyage.Load(lastSave);
            if(saved==null && !survey) {
                lastSave=PlayerPrefs.GetString(Slot+".backup","");
                saved=Voyage.Load(lastSave);
                recovered=saved!=null;
                if(!recovered) lastSave="";
            }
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
            sea.Anchor(game); guide=null; focusBed=-1;
            game.Notice=Notify;
            yaw=game.Heading; pitch=25;
            drivePosition=new Vector3(game.X,0,game.Z); driveYaw=yaw;
            fillLevel=(float)game.Bag/game.Capacity;
            accumulator=0; velocity=Vector3.zero;
            motor=step=noticeTime=0;

        }
        void Show(Page next)
        {
            page=next; captured=Pointer;
            if(!Playing) velocity=Vector3.zero;
            table.gameObject.SetActive(next==Page.Inspect);
            view.clearFlags=next==Page.Inspect ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            view.backgroundColor=RGB("102e39");
            Cursor.lockState=captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=!captured;
            suppress=true;
            useAction=sendAction=trim=pull=braking=false;
            fingerMove=fingerAim=-1; pad=Vector2.zero;
            bool map=next==Page.Chart;
            view.orthographic=map;
            view.cullingMask=map ? ~((1<<8)|(1<<9)) : ~(1<<8);
            Shader.SetGlobalFloat("_Overview",map ? 1 : 0);
            QualitySettings.shadowDistance=map ? 210 : 46;
            if(map) { worldMap=game.Afloat; OpenMap(); }
            view.farClipPlane=map ? 3000 : next==Page.Inspect ? 14 : 340;
            if(next==Page.Pause || next==Page.Arrival) Save();
        }
        void Save()
        {
            if(survey || !hasJourney) return;
            // Only rotate in a save that was successfully loaded or written in
            // this session. Re-reading every archived island stalls long journeys.
            string old=lastSave;
            string data=game.Save();
            // Keep space for browser settings even on a fully charted voyage.
            // The live save always has priority over the rollback copy.
            if(data.Length+old.Length>950000) PlayerPrefs.DeleteKey(Slot+".backup");
            else if(old!="" && old!=data) PlayerPrefs.SetString(Slot+".backup",old);
            lastSave=data;
            PlayerPrefs.SetString(Slot,data);
            PlayerPrefs.SetInt("pace",pace?1:0);
            PlayerPrefs.SetInt("tapTools",tapTools?1:0);
            PlayerPrefs.SetInt("light",eco?1:0);
            PlayerPrefs.SetInt("steady",steady?1:0);
            PlayerPrefs.SetInt("deckView",raised?1:0);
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
            if(recovered) { Notify("Recovered your previous save"); recovered=false; }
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
                        game.Helm(axes.x,axes.y,Input.GetKey(KeyCode.LeftShift) || useTouch && axes.y>.85f,braking);
                        continue;
                    }
                    bool lit=game.Lit;
                    velocity=Vector3.MoveTowards(velocity,dir,Voyage.Tick*13);
                    game.Step(new Controls{X=velocity.x,Z=velocity.z,Heading=yaw,Trim=trim,Pull=pull,Pace=pace,
                        Run=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || (useTouch && axes.magnitude>.89f),
                        Interact=useAction,Send=sendAction});
                    useAction=sendAction=false;
                    if(!lit && game.Lit) Show(Page.Arrival);
                }
                if(focusBed>=0 && game.State(focusBed)>=Bed.Packed) focusBed=game.FindPatch(true);
                saveClock+=dt;
                if(saveClock>=12) Save();
            }
            if(Playing) { noticeTime-=dt; toastFlash-=dt; }
            else { trim=pull=moving=false; }
            sea.Homecoming(page==Page.Arrival && game.Won,simClock,dt);
            PositionCamera(dt);
            bool world=page==Page.Chart && worldMap;
            Shader.SetGlobalFloat("_Atlas",world ? 1 : 0);
            sea.Draw(simClock,page==Page.Chart,world);
            AnimateRig(dt);
            harbor.Animate(simClock,dt,view,rig,world);
        }
        void ReadInput(float dt)
        {
            if(page==Page.Title && Input.GetKeyDown(KeyCode.Return)) { StartVoyage(); return; }
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(page==Page.Inspect || page==Page.Bagging) Show(Page.Workshop);
                else if(Playing) Show(Page.Pause);
                else if(page==Page.Pause || page==Page.Chart || page==Page.Workshop) Show(Page.Field);
                else if(page==Page.Reset) Show(Page.Title);
                return;
            }
            if(page==Page.Inspect) { Orbit(dt); return; }
            if(page==Page.Workshop && Input.GetKeyDown(KeyCode.V)) { Inspect(); return; }
            if((Playing || page==Page.Workshop || page==Page.Bagging) && (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.B)))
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
                braking=Input.GetKey(KeyCode.Space);
                if(Input.GetKeyDown(KeyCode.E)) DockAction();
                return;
            }
            if(Input.GetKeyDown(KeyCode.C)) raised=!raised;
            if(Input.GetKeyDown(KeyCode.Z)) { pace=!pace; Notify(pace ? "Row pace on" : "Row pace off"); }
            if(Input.GetKeyDown(KeyCode.N)) TrackPatch();
            if(Input.GetKeyDown(KeyCode.T) && game.Bagger>0)
            {
                game.ToggleBagger(); Notify(game.AutoBag ? "Auto-bag on" : "Auto-bag off"); Save();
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
            if(tapTools) {
                if(!suppress && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))) trim=!trim;
                if(!suppress && (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.F))) pull=!pull;
            } else {
                trim=!suppress && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space));
                pull=!suppress && (Input.GetMouseButton(1) || Input.GetKey(KeyCode.F));
            }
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
                if(game.Transit>0) Notify("Bumble is making a delivery");
                else if(game.Level(Module.Bee)<2) Notify("Fit the Bee courier at the workshop");
                else if(game.Bag==0) Notify("Your catcher is empty");
                else sendAction=true;
            }
        }

        void TrackPatch()
        {
            if(focusBed>=0) { focusBed=-1; Notify("Field marker off"); return; }
            focusBed=game.FindPatch(true);
            if(focusBed<0) Notify(game.Packed>0 ? "Deliver the last load" : "All cuttings delivered");
            else Notify("Following the next patch");
        }
        void SwitchAttachment()
        {
            if(game.Port==0) { Notify("Special tools arrive at Thistle Sound"); return; }
            game.ChangeTool();
            Notify(game.Special ? Route.Specialty[game.Region]+"    /    One-pass reeds" : "Wide deck fitted");
        }
        void FieldPost()
        {
            if(game.Level(Module.Dynamo)<2) { Notify("Upgrade Dynamo to rank 2 first"); return; }
            game.PlacePost(); Notify("Field press deployed");
        }
        void PositionCamera(float dt)
        {
            if(page==Page.Chart) { MapCamera(dt); return; }
            if(page==Page.Inspect) { ShowroomCamera(); return; }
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
                if(game.Won)
                {
                    tr.position=sea.Packet+new Vector3(14,6.7f,-20);
                    tr.LookAt(sea.Packet+new Vector3(-6.4f,3.28f,2));
                    view.fieldOfView=46;
                    return;
                }
                float tower=game.Coast.TowerX-1.65f;
                tr.position=new Vector3(tower-8.2f,4.2f,game.Length-11.6f);
                tr.LookAt(new Vector3(tower-6.4f,7.66f,game.Length+5));
                view.fieldOfView=58;
                return;
            }
            if(game.Afloat) { ChaseBoat(dt); return; }
            view.fieldOfView=Mathf.Lerp(67,steady ? 67 : game.Gust>0 ? 71:67,.85f);
            if(moving) step+=dt*9.8f;
            float bob=steady ? 0 : Mathf.Sin(step)*.012f*velocity.magnitude;
            Vector3 forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            bool chase=raised && MowerClear(forward);
            lift=Mathf.MoveTowards(lift,chase ? 1 : 0,dt*3.4f);
            float high=Mathf.SmoothStep(0,1,lift);
            // Clear the operator's head before pulling the camera back.
            tr.position=new Vector3(game.X,1.52f+bob*(1-high)+2.94f*Mathf.SmoothStep(0,1,lift*1.32f),game.Z)
                -forward*(3.60f*Mathf.SmoothStep(0,1,(lift-.21f)/.79f))
                +Vector3.Cross(Vector3.up,forward)*(1.65f*high);
            tr.rotation=Quaternion.Euler(Mathf.Lerp(pitch,Mathf.Clamp(46+(pitch-25)*.53f,27,65),high),yaw-18*high,0);
        }
    }
}
