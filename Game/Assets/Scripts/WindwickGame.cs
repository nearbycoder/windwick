using UnityEngine;
using System;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame : MonoBehaviour
    {
        enum Page { Title, Field, Workshop, Bagging, Inspect, Chart, Pause, Reset, Arrival, Orders, Kits, Replant, Log, Boatyard }
        const string Slot="windwick.v1";
        Voyage game;
        Harbor harbor;
        Archipelago sea;
        Camera view;
        Page page;
        bool hasJourney, eco, steady, captured, useTouch, survey;
        bool raised, pace, tapTools, recovered, showFrames;
        int frameCap;
        readonly FrameMeter meter=new FrameMeter();
        void CycleRate() {
            frameCap=frameCap==30 ? 60 : frameCap==60 ? 120 : 30;
            Application.targetFrameRate=frameCap;
        }
        bool lineLock,leftNext,readout,daylight;
        float surveyHour=-1;
        RowTurn turn;
        RowDrive drive;
        void StopDrive()
        {
            if(drive==null) return;
            Notify($"Row   ·   {drive.Distance(game):0.0} m    /    {drive.Cuttings(game):N0} cuttings");
            velocity=Vector3.zero;
            drive=null;
        }
        void ToggleDrive() {
            if(drive!=null) { StopDrive(); return; }
            if(!trim) { Notify("Mow first, then start a row"); return; }
            if(turn==null && !game.NearDock) drive=new RowDrive(game,yaw);
        }
        void SquareUp() {
            if(turn!=null) return;
            StopDrive();
            yaw=45*Mathf.Round(yaw/45);
            lineLock=true;
            Notify($"Heading snapped to {Mathf.Repeat(yaw,360):000}°");
        }
        float fov,catchRate;
        int cutSample;
        long rateStart;
        void StartTurn()
        {
            if(game.Afloat || game.NearDock || turn!=null) return;
            StopDrive(); turn=new RowTurn(game,yaw,leftNext);
            leftNext=!leftNext;
            velocity=Vector3.zero;
        }
        void LockLine()
        {
            StopDrive(); lineLock=!lineLock;
            Notify(lineLock ? "Heading locked    ·    Look up or down" : "Free steering");
        }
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
            bool profile=Array.IndexOf(Environment.GetCommandLineArgs(),"-windwickProfile")>=0;
            survey=profile || Array.IndexOf(Environment.GetCommandLineArgs(),"-windwickSurvey")>=0;
            useTouch=Application.isMobilePlatform || (Input.touchSupported && !Input.mousePresent);
            bowView=PlayerPrefs.GetInt("bowView",0)!=0;
            eco=PlayerPrefs.GetInt("light",useTouch ? 1:0)!=0;
            steady=PlayerPrefs.GetInt("steady",0)!=0;
            pace=!survey && PlayerPrefs.GetInt("pace",0)!=0;
            tapTools=!survey && PlayerPrefs.GetInt("tapTools",0)!=0;
            raised=!survey && PlayerPrefs.GetInt("deckView",0)!=0;
            sensitivity=PlayerPrefs.GetFloat("look",1);
            daylight=!survey && PlayerPrefs.GetInt("daylight",0)!=0;
            readout=!survey && PlayerPrefs.GetInt("readout",0)!=0;
            fov=survey ? 67 : Mathf.Clamp(PlayerPrefs.GetFloat("fov",67),55,87);
            if(survey) eco=steady=bowView=useTouch=false;
            int standard=useTouch ? 60 : 120;
            frameCap=survey ? standard : PlayerPrefs.GetInt("frameCap",standard);
            if(frameCap!=30 && frameCap!=60 && frameCap!=120) frameCap=standard;
            showFrames=!survey && PlayerPrefs.GetInt("showFrames",0)!=0;
            Application.targetFrameRate=profile ? -1 : frameCap;
            Application.runInBackground=survey;
            QualitySettings.vSyncCount=0;
            QualitySettings.shadowDistance=46;
            QualitySettings.shadowCascades=2;
            QualitySettings.shadowResolution=ShadowResolution.High;
            QualitySettings.antiAliasing=eco ? 0 : 4;
            useGUILayout=false;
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
            if(profile) StartCoroutine(ProfileRun());
            else if(survey) StartCoroutine(Survey());
        }

        void LoadPort()
        {
            harbor?.Release();
            harbor=new Harbor(game,eco);
            sea.Anchor(game); guide=null; focusBed=-1; search=Search.Beacon;
            game.Notice=Notify;
            yaw=game.Heading; pitch=25;
            drivePosition=new Vector3(game.X,0,game.Z); driveYaw=yaw;
            fillLevel=(float)game.Bag/game.Capacity;
            accumulator=0; velocity=Vector3.zero;
            motor=step=noticeTime=0;
            placed=lineLock=leftNext=false; turn=null; drive=null; assist=null;
            catchRate=0; rateStart=game.Ticks; cutSample=game.Cut;

        }
        void Show(Page next)
        {
            meter.Reset();
            page=next; captured=Pointer;
            if(!Playing) { velocity=Vector3.zero; assist=null; turn=null; drive=null; }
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
            if(map) { worldMap=game.Afloat; filter=0; OpenMap(); }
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
            PlayerPrefs.SetInt("frameCap",frameCap);
            PlayerPrefs.SetInt("showFrames",showFrames?1:0);
            PlayerPrefs.SetInt("light",eco?1:0);
            PlayerPrefs.SetInt("steady",steady?1:0);
            PlayerPrefs.SetInt("bowView",bowView?1:0);
            PlayerPrefs.SetInt("deckView",raised?1:0);
            PlayerPrefs.SetFloat("look",sensitivity);
            PlayerPrefs.SetInt("daylight",daylight ? 1:0);
            PlayerPrefs.SetInt("readout",readout ? 1:0); PlayerPrefs.SetFloat("fov",fov);
            PlayerPrefs.Save(); saveClock=0;
        }
        void OnApplicationPause(bool paused) { if(paused && Playing && !survey) Show(Page.Pause); }
        void OnApplicationFocus(bool focused) { if(!focused && Playing && !survey) Show(Page.Pause); }
        void OnApplicationQuit() => Save();
        void Notify(string msg) { notice=msg; noticeTime=1.85f; toastFlash=.26f; }
        void StartVoyage()
        {
            hasJourney=true;
            Show(game.Won && !game.Afloat ? Page.Arrival : Page.Field);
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
            if(showFrames && Playing) meter.Record(Time.unscaledDeltaTime);
            if(!survey) ReadInput(dt);
            if(Playing && !survey)
            {
                Vector2 axes=useTouch ? pad : game.Afloat ? new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")) :
                    new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0)-(Input.GetKey(KeyCode.A) ? 1 : 0),
                        (Input.GetKey(KeyCode.W) ? 1 : 0)-(Input.GetKey(KeyCode.S) ? 1 : 0));
                Vector3 dir=Quaternion.Euler(0,yaw,0)*new Vector3(axes.x,0,axes.y);
                if(axes.sqrMagnitude>.001f) StopDrive();
                moving=dir.sqrMagnitude>.04f || drive!=null;
                accumulator+=dt;
                while(accumulator>=Voyage.Tick && Playing)
                {
                    accumulator-=Voyage.Tick;
                    if(game.Afloat)
                    {
                        DriveBoat(axes);
                        continue;
                    }
                    bool lit=game.Lit;
                    velocity=Vector3.MoveTowards(velocity,dir,Voyage.Tick*13);
                    var input=new Controls{X=velocity.x,Z=velocity.z,Heading=yaw,Trim=trim,Pull=pull,Pace=pace,
                        Run=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || (useTouch && axes.magnitude>.89f),
                        Interact=useAction,Send=sendAction};
                    if(drive!=null) {
                        input.X=input.Z=0;
                        if(!drive.Apply(game,ref input)) StopDrive();
                    }
                    if(turn!=null) {
                        if(turn.Apply(game,ref input)) turn=null;
                        velocity=Vector3.zero; yaw=input.Heading;
                    }
                    game.Step(input);
                    if(game.Ticks-rateStart>=25) {
                        catchRate=Mathf.Lerp(catchRate,(game.Cut-cutSample)*50f/(game.Ticks-rateStart),.68f);
                        rateStart=game.Ticks; cutSample=game.Cut;
                    }
                    useAction=sendAction=false;
                    if(!lit && game.Lit) Show(Page.Arrival);
                }
                if(!game.Afloat && placed && game.Distance(marker.x,marker.z)<1.6f) { placed=false; Notify("Reached your pin"); }
                if(!game.Afloat && focusBed>=0 && (game.State(focusBed)>=Bed.Packed || search==Search.Order && game.OrderLeft==0 || search==Search.Crop && !game.NeedsType)) Follow(search);
                saveClock+=dt;
                if(saveClock>=12) Save();
            }
            if(Playing) { noticeTime-=dt; toastFlash-=dt; }
            else { trim=pull=moving=false; }
            sea.Homecoming((page==Page.Arrival || page==Page.Replant) && game.Won,simClock,dt);
            PositionCamera(dt);
            bool world=page==Page.Chart && worldMap;
            Shader.SetGlobalFloat("_Atlas",world ? 1 : 0);
            int highlight=page==Page.Chart && !world ? lens :
                Playing && !game.Afloat && !quiet ? (search==Search.Order ? 1 : search==Search.Loose ? 2 : search==Search.Crop ? 3 : 0) : 0;
            Shader.SetGlobalVector("_Lens",new Vector4(highlight==1 ? 1 : 0,highlight==2 ? 1 : 0,highlight==3 ? game.Variety : 0,0));
            harbor.SetSky(daylight || page==Page.Chart || page==Page.Boatyard || page==Page.Inspect ? 10.5f :
                surveyHour>=0 ? surveyHour : Harbor.Hour(game.Time));
            sea.Draw(simClock,page==Page.Chart,world,page==Page.Boatyard ? hullPreview : -1,eco);
            AnimateRig(dt);
            harbor.Animate(simClock,dt,view,rig,world);
        }
        void ReadInput(float dt)
        {
            if(page==Page.Title && Input.GetKeyDown(KeyCode.Return)) { StartVoyage(); return; }
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(page==Page.Log) CloseLog();
                else if(page==Page.Boatyard) Show(Page.Log);
                else if(page==Page.Replant) Show(Page.Arrival);
                else if(page==Page.Inspect || page==Page.Bagging || page==Page.Kits) Show(Page.Workshop);
                else if(Playing) Show(Page.Pause);
                else if(page==Page.Pause || page==Page.Chart || page==Page.Workshop || page==Page.Orders) Show(Page.Field);
                else if(page==Page.Reset) Show(Page.Title);
                return;
            }
            if(Input.GetKeyDown(KeyCode.I)) {
                if(page==Page.Log) CloseLog();
                else if(Playing || page==Page.Orders || page==Page.Chart || page==Page.Arrival) OpenLog();
                return;
            }
            if(page==Page.Boatyard) {
                if(Input.GetKeyDown(KeyCode.LeftArrow)) hullPreview=(hullPreview+7)%8;
                if(Input.GetKeyDown(KeyCode.RightArrow)) hullPreview=(hullPreview+1)%8;
                return;
            }
            if((Playing || page==Page.Orders || page==Page.Chart) && Input.GetKeyDown(KeyCode.J)) {
                if(page==Page.Orders) Show(Page.Field); else Orders(page==Page.Chart && worldMap ? game.Destination : game.Port);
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
                if(Input.GetKeyDown(KeyCode.P)) ToggleAssist();
                if(Input.GetKeyDown(KeyCode.C)) bowView=!bowView;
                if(Input.GetKeyDown(KeyCode.E)) DockAction();
                return;
            }
            if(Input.GetKeyDown(KeyCode.C)) raised=!raised;
            if(Input.GetKeyDown(KeyCode.Z)) { pace=!pace; Notify(pace ? "Row pace on" : "Row pace off"); }
            if(Input.GetKeyDown(KeyCode.N)) TrackPatch();
            if(Input.GetKeyDown(KeyCode.L)) LockLine();
            if(Input.GetKeyDown(KeyCode.K)) SquareUp();
            if(Input.GetKeyDown(KeyCode.U)) {
                if(turn!=null) turn=null;
                else {
                    if(Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D)) leftNext=Input.GetKey(KeyCode.A);
                    StartTurn();
                }
            }
            if(Input.GetKeyDown(KeyCode.T) && game.Bagger>0)
            {
                game.ToggleBagger(); Notify(game.AutoBag ? "Auto-bag on" : "Auto-bag off"); Save();
            }
            if(!suppress)
            {
                if(!lineLock && drive==null && turn==null) yaw+=Input.GetAxisRaw("Mouse X")*sensitivity*2.08f;
                pitch-=Input.GetAxisRaw("Mouse Y")*sensitivity*2.08f;
                if(drive==null && turn==null && Input.GetKey(KeyCode.LeftArrow)) yaw-=125*dt;
                if(drive==null && turn==null && Input.GetKey(KeyCode.RightArrow)) yaw+=125*dt;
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
            if(Input.GetKeyDown(KeyCode.X)) ToggleDrive();
            if(Input.GetKeyDown(KeyCode.E))
            {
                if(game.NearDock) DockAction();
                else if(game.AtOrders) Orders(game.Port);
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
            if(focusBed>=0) { focusBed=-1; search=Search.Beacon; Notify("Field marker off"); return; }
            placed=false; search=Search.Beacon; focusBed=game.FindPatch(true);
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
            if(!game.PlacePost()) { Notify("Move to an open spot in the meadow"); return; }
            Notify("Field press deployed"); Save();
        }
        void PositionCamera(float dt)
        {
            if(page==Page.Chart) { MapCamera(dt); return; }
            if(page==Page.Inspect) { ShowroomCamera(); return; }
            if(page==Page.Boatyard) { SlipCamera(); return; }
            var tr=view.transform;
            if(page==Page.Title || page==Page.Reset)
            {
                float w=game.Half, l=game.Length;
                tr.position=new Vector3(-w*.32f,3.85f+.10f*Mathf.Sin(simClock*.42f),.035f*l);
                tr.LookAt(new Vector3(-w*.21f,4.21f,l+.3f));
                view.fieldOfView=54;
                return;
            }
            if(page==Page.Arrival || page==Page.Replant)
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
            float lensAngle=fov+(!steady && game.Gust>0 ? 3.5f : 0);
            view.fieldOfView=Playing && Mathf.Abs(view.fieldOfView-lensAngle)<5 ?
                Mathf.Lerp(view.fieldOfView,lensAngle,1-Mathf.Exp(-5*dt)) : lensAngle;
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
