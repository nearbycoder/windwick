using UnityEngine;
using System.Collections;
using System.IO;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        // Smoke-test a built player. This run has an isolated, unsaved voyage.
        IEnumerator Survey()
        {
            var args=System.Environment.GetCommandLineArgs();
            string dir=args[System.Array.IndexOf(args,"-windwickSurvey")+1];
            Directory.CreateDirectory(dir);
            IEnumerator Photo(string name)
            {
                for(int i=0;i<6;i++) yield return null;
                yield return new WaitForEndOfFrame();
                Texture2D snap=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir,name+".png"),snap.EncodeToPNG());
                Destroy(snap);
            }
            bool DialOK()
            {
                float expected=Mathf.Lerp(118,-118,(float)game.Bag/game.Capacity);
                return Mathf.Abs(Mathf.DeltaAngle(needle.localEulerAngles.z,expected))<1;
            }
            yield return new WaitForSecondsRealtime(.65f);
            yield return Photo("Title");
            StartVoyage(); yield return Photo("Arrival");
            CycleRate(); if(Application.targetFrameRate!=30) Debug.LogError("Low frame target");
            CycleRate(); if(Application.targetFrameRate!=60) Debug.LogError("Medium frame target");
            CycleRate(); if(Application.targetFrameRate!=120) Debug.LogError("High frame target");
            showFrames=true;
            yield return new WaitForSecondsRealtime(.83f);
            yield return Photo("Frames"); showFrames=false;
            quiet=true;
            pitch=-6; yaw=78; surveyHour=17.8f; yield return Photo("Evening");
            surveyHour=21; yield return Photo("Night"); surveyHour=-1; yaw=0;
            quiet=true; pitch=27; trim=true;
            for(int i=0;i<Attachments.Length;i++)
            {
                previewHead=i; yield return Photo("Tool"+i);
            }
            quiet=false; previewHead=-1;
            Show(Page.Workshop); yield return Photo("Store");
            game.TrackModule(Module.Head); yield return Photo("Wishlist");
            Show(Page.Field); yield return Photo("Budget"); game.TrackModule(Module.Head);
            Show(Page.Bagging); yield return Photo("Bagging");
            Show(Page.Kits); yield return Photo("Kits");
            OpenLog(true); yield return Photo("Album");
            Follow(Search.Ticket); Show(Page.Field); pitch=12;
            yaw=Mathf.Atan2(game.BedX(focusBed)-game.X,game.BedZ(focusBed)-game.Z)*Mathf.Rad2Deg;
            yield return Photo("Stub"); pitch=27; yaw=0;
            Orders(0); yield return Photo("Orders");
            Follow(Search.Order); Show(Page.Field); yield return Photo("OrderTrail");
            Show(Page.Chart); yield return Photo("OrderMap");
            focusBed=-1; search=Search.Beacon;
            Inspect();
            exhibit=1; yield return Photo("Workbench");
            paintPreview=1; yield return Photo("Paint");
            paintPreview=0;
            exhibit=3; orbitAngle=204; orbitTilt=32; yield return Photo("Vacuum");
            Show(Page.Field);
            pace=tapTools=readout=lineLock=true; TrackPatch(); yield return Photo("Guide");
            if(!eco) {
                harbor.Release(); harbor=new Harbor(game,true);
                yield return Photo("Eco");
                harbor.Release(); harbor=new Harbor(game,false);
            }
            Show(Page.Chart); yield return Photo("Tracker");
            var goal=new Vector3(2.5f,0,game.Length*.67f);
            DropPin(view.WorldToScreenPoint(goal));
            if(!placed || (marker-goal).magnitude>.01f) { Debug.LogError("Map pin misplaced"); Application.Quit(7); yield break; }
            yield return Photo("Pin"); placed=false;
            Show(Page.Pause); yield return Photo("Settings");
            if(trim || pull || moving) { Debug.LogError("Paused with a tool running"); Application.Quit(6); yield break; }
            Show(Page.Field); pace=tapTools=readout=lineLock=false; focusBed=-1;
            // Compare the same swath before and after collection.
            raised=true; lift=1; trim=true; pull=false; yaw=0; pitch=28; quiet=true;
            for(int i=0;i<77;i++) {
                game.Step(new Controls {Z=1,Trim=true});
                if(i%2==0) yield return null;
                if(i==39) yield return Photo("Spray");
            }
            trim=false;
            Show(Page.Chart); lens=2; yield return Photo("Loose"); Show(Page.Field);
            for(int i=0;i<36;i++) game.Step(new Controls {Z=1});
            yaw=180; pitch=34;
            yield return new WaitForSecondsRealtime(.52f);
            yield return Photo("Clippings");
            pull=true;
            for(int i=0;i<108;i++) {
                game.Step(new Controls {Z=-1,Heading=180,Pull=true});
                if(i%2==0) yield return null;
                if(i==21) yield return Photo("Collecting");
            }
            pull=false;
            for(int i=0;i<108;i++) game.Step(new Controls{Z=1,Heading=180});
            yield return new WaitForSecondsRealtime(.6f);
            yield return Photo("Mown");
            raised=false; lift=0; yaw=180; pitch=6;
            yield return Photo("Yard");
            yaw=134; pitch=11; yield return Photo("Board");
            game=new Voyage(); LoadPort();
            trim=true; pace=true; quiet=false; yaw=0; pitch=21;
            ToggleDrive();
            for(int t=0;t<900 && drive!=null;t++) {
                var next=new Controls {Trim=true, Pace=true};
                if(!drive.Apply(game,ref next)) { StopDrive(); break; }
                game.Step(next);
                if(t==95) yield return Photo("StraightRow");
            }
            if(game.Z<game.Length-2 || drive!=null) Debug.LogError("Row failed to stop");
            StartTurn();
            for(int t=0;t<200 && turn!=null;t++) {
                var next=new Controls();
                if(turn.Apply(game,ref next)) turn=null;
                game.Step(next); yaw=next.Heading;
            }
            ToggleDrive();
            for(int t=0;t<900 && drive!=null;t++) {
                var next=new Controls {Trim=true, Pace=true};
                if(!drive.Apply(game,ref next)) { StopDrive(); break; }
                game.Step(next);
            }
            trim=pace=false;
            game=Voyage.Load(game.Save()); LoadPort();
            if(game.Z>1.2f) Debug.LogError("Reverse row missed");
            Show(Page.Chart); yield return Photo("Rows"); Show(Page.Field);
            game=new Voyage(); LoadPort();
            // Exercise the physical dial with actual harvested cargo.
            var tester=new Pilot();
            bool halfChecked=false, bonusChecked=false;
            for(int i=0;i<800 && game.Bag<game.Capacity;i++) {
                game.Step(tester.Drive(game));
                if(i%4==0) yield return null;
                if(!bonusChecked && game.Bag*10>=game.Capacity*9 && game.Bag<game.Capacity) {
                    bonusChecked=true;
                    yield return Photo("Bonus");
                }
                if(!halfChecked && game.Bag>=game.Capacity/2) {
                    yaw=game.Heading; pitch=31;
                    yield return new WaitForSecondsRealtime(.55f);
                    yield return Photo("GaugeHalf");
                    Debug.Log($"Half dial sample {game.Bag}/{game.Capacity} angle {needle.localEulerAngles.z}");
                    halfChecked=game.Bag==game.Capacity/2 && DialOK();
                }
            }
            yaw=game.Heading; pitch=31;
            yield return new WaitForSecondsRealtime(.65f);
            yield return Photo("GaugeFull");
            game.TrackKit(Voyage.Kit.Skirts); yield return Photo("KitBudget"); game.TrackKit(Voyage.Kit.Skirts);
            Debug.Log($"Full dial {game.Bag}/{game.Capacity} angle {needle.localEulerAngles.z}");
            if(!halfChecked || !bonusChecked || game.Bag!=game.Capacity || !DialOK())
            { Debug.LogError("Catcher dial failed to track fill"); Application.Quit(4); yield break; }
            // Approach the feed rollers with a full load, then watch unloading.
            for(int i=0;i<450 && game.Bag>0;i++) {
                float x=Voyage.PressX-game.X,z=Voyage.PressZ-game.Z;
                yaw=Mathf.Atan2(x,z)*Mathf.Rad2Deg; pitch=11;
                if(Mathf.Abs(game.Distance(Voyage.PressX,Voyage.PressZ)-4.5f)<.044f) yield return Photo("Press");
                game.Step(new Controls {X=x,Z=z,Heading=yaw});
                if(i%5==0) yield return null;
            }
            yield return new WaitForSecondsRealtime(.23f);
            yield return Photo("Feeding");
            yield return new WaitForSecondsRealtime(.45f);
            Debug.Log($"Unloaded dial {game.Bag}/{game.Capacity} angle {needle.localEulerAngles.z}");
            if(game.Bag!=0 || !DialOK())
            { Debug.LogError("Catcher dial failed to empty"); Application.Quit(5); yield break; }
            quiet=false;
            game=new Voyage(); LoadPort(); Show(Page.Field);
            if(System.Array.IndexOf(args,"-toolsOnly")>=0) { Application.Quit(0); yield break; }
            var bot=new Pilot();
            for(int port=0;port<Route.Stops;port++)
            {
                if(port>0) {
                    if(!game.TakeCase()) { Debug.LogError("Freight unavailable"); Application.Quit(10); yield break; }
                    Show(Page.Field); yaw=180; pitch=14;
                    var trip=new Crossing(port);
                    bool crossed=false, boarded=false, wildlife=false;
                    for(int t=0;t<18000 && !crossed;t++)
                    {
                        crossed=trip.Drive(game);
                        if(!boarded && game.Afloat) {
                            boarded=true; Show(Page.Field); yaw=game.Course;
                            if(port==1) {
                                yield return Photo("Embarked");
                                showFrames=true; useTouch=true;
                                yield return new WaitForSecondsRealtime(.8f);
                                yield return Photo("TouchDockStats");
                                useTouch=false; yield return Photo("HelmStats"); showFrames=false;
                                ToggleAssist(); yield return Photo("Assist"); assist=null; noticeTime=0;
                                Show(Page.Chart); yield return Photo("Ocean");
                                filter=2; yield return Photo("FreightRoute"); Show(Page.Field);
                            }
                        }
                        if(port==1) {
                            if(!wildlife && game.Afloat && sea.Breaching) {
                                wildlife=true; yaw=game.Course; yield return Photo("Pod");
                            }
                            if(t==175) yield return Photo("Pier");
                            if(t==394) {
                                yaw=game.Course; yield return Photo("Cruise"); bowView=true;
                                yield return Photo("Bow"); useTouch=true; yield return Photo("BoatTouch");
                                useTouch=false; bowView=false;
                            }
                            if(game.Afloat && game.Dock<0 && game.BoatX>97 && game.BoatZ>-52 && t%16==0)
                            {yaw=game.Course; yield return Photo("Approach");}
                        }
                        if(t%(port==1 ? 16 : 220)==0) yield return null;
                    }
                    if(!crossed || game.Port!=port || game.Shipments!=port) { Debug.LogError("Crossing failed"); Application.Quit(3); yield break; }
                    LoadPort(); Show(Page.Field);
                    yield return null;
                    if(port%Route.Legs==0 || port==1 || port==53) yield return Photo("Port"+(port+1));
                }
                float start=Time.realtimeSinceStartup;
                int frame=0;
                for(int i=0;!game.Lit && i<2500;i++)
                {
                    int steps=port==0 ? 6 : 280;
                    for(int j=0;j<steps && !game.Lit;j++)
                    {
                        var controls=bot.Drive(game);
                        trim=controls.Trim; pull=controls.Pull; moving=true;
                        game.Step(controls);
                        if(i>75 || port!=0) bot.Equip(game);
                    }
                    yaw=game.Heading; pitch=29;
                    if(i==15 && port==0) yield return Photo("Harvest");
                    if(i==27 && port==16) {
                        Show(Page.Chart); lens=3; yield return Photo("Crop");
                        Follow(Search.Crop);
                        if(focusBed<0 || game.Breed(focusBed)!=game.Variety) Debug.LogError("Wrong crop target");
                        Show(Page.Field); yield return Photo("FollowCrop");
                        focusBed=-1; search=Search.Beacon;
                    }
                    if(i==27 && port==14) { Show(Page.Chart); yield return Photo("TallMap"); Show(Page.Field); }
                    if(i==27 && port==53) { Show(Page.Chart); yield return Photo("LastMap"); Show(Page.Field); }
                    if(i==18 && port==4) { yaw=game.Heading-39; pitch=7; yield return new WaitForSecondsRealtime(.74f); yield return Photo("Courier"); }
                    if(i==18 && port==42) {
                        var snapshot=game.Save();
                        for(int k=0;k<4;k++) game.Fit((Voyage.Kit)k);
                        if(!game.On(Voyage.Kit.Skirts)) Debug.LogError("Missing skirt");
                        Show(Page.Kits); yield return Photo("KitCheck");
                        game.ReverseHitch(); game.CycleDispatch();
                        yield return Photo("SettingsKits");
                        Inspect(); exhibit=2; orbitAngle=167; orbitTilt=32; magnification=1.06f; yield return Photo("Skirts");
                        Show(Page.Field);
                        if(game.PlacePost()) {
                            yaw=Mathf.Atan2(game.PostX-game.X,game.PostZ-game.Z)*Mathf.Rad2Deg; pitch=27; quiet=true; raised=false;
                            yield return Photo("Baler"); quiet=false;
                        }
                        game=Voyage.Load(snapshot); LoadPort(); Show(Page.Field);
                    }
                    if(i==12 && port==42) {
                        Show(Page.Workshop); yield return Photo("LateShop");
                        Show(Page.Bagging); yield return Photo("Fitted");
                        Inspect(); exhibit=2; yield return Photo("Triple");
                        Show(Page.Field);
                    }
                    if(i==25 && port==0) { useTouch=true; yield return Photo("Touch"); useTouch=false; }
                    if(i==74 && port==0)
                    {
                        Show(Page.Workshop); yield return Photo("Workshop");
                        Show(Page.Chart); yield return Photo("Chart");
                        mapZoom=mapTargetZoom=1.68f; mapTargetAngle=mapAngle=34; yield return Photo("Zoomed");
                        Show(Page.Pause); yield return Photo("Pause");
                        Show(Page.Field); start=Time.realtimeSinceStartup; frame=0;
                    }
                    if(port==0 && i==170 || port%6==0 && i==19) yield return Photo("Sweep"+port);
                    frame++;
                    yield return null;
                }
                Debug.Log($"SURVEY port {port+1} lit={game.Lit} sold={game.Sold}, {frame} rendered frames in {Time.realtimeSinceStartup-start:0.000}s");
                if(!game.Lit) {Application.Quit(2); yield break;}
                Show(Page.Arrival);
                if(port==0) {
                    yield return Photo("Beacon");
                    OpenLog(); yield return Photo("Manifest"); Show(Page.Arrival);
                    Orders(0); yield return Photo("Pay");
                    dispatch=true; yield return Photo("Dispatch"); Show(Page.Arrival);
                }
                if(port==50) {
                    Show(Page.Kits); lateKits=true; yield return Photo("LateKits"); lateKits=false; Show(Page.Arrival);
                }
                if(port==8) yield return Photo("Glass");
                if(port==31) yield return Photo("Frost");
            }
            Debug.Log($"Meadow shared vertices {Meadow.SharedVertices} across all ports");
            yield return Photo("Finale");
            yield return new WaitForSecondsRealtime(1.25f);
            yield return Photo("Return");
            OpenLog(true); yield return Photo("Archive");
            Show(Page.Boatyard);
            hullPreview=1; yield return Photo("Atlantic"); hullPreview=7; yield return Photo("Midnight");
            Show(Page.Replant); yield return Photo("Replant");
            Orders(0); yield return Photo("Pending");
            Debug.Log($"Complete: {game.Time:F1}s, {game.Ranks} ranks, {game.Bagger} add-ons, {game.LifetimeSold} pressed");
            // Complete a separate district without bypassing the press or payment.
            Show(Page.Field);
            var work=new Voyage(); var jobs=new Pilot {FinishField=true};
            for(int i=0;i<6;i++) {
                if(i!=0) {
                    var trip=new Crossing(i);
                    for(int tick=0;tick<18000 && !trip.Drive(work);tick++) if(tick%1200==0) yield return null;
                }
                for(int tick=0;tick<80000 && !work.Lit;tick++) {
                    jobs.Equip(work); work.Step(jobs.Drive(work));
                    if(tick%1600==0) yield return null;
                }
                if(!work.Claim(i) || !work.Lit) { Debug.LogError("District failed"); Application.Quit(8); yield break; }
            }
            if(!work.Pennant(0)) { Debug.LogError("District award missing"); Application.Quit(9); yield break; }
            game=work; LoadPort(); Orders(5); yield return Photo("District");
            if(!game.TakeCase() || !game.PaintBoat(2)) Debug.LogError("Boatyard rewards");
            Show(Page.Boatyard); hullPreview=2; yield return Photo("Boatyard");
            Show(Page.Field); quiet=true; yaw=180; pitch=12;
            var board=new Crossing(6);
            for(int i=0;!game.Afloat && i<3000;i++) {
                board.Drive(game);
                if(game.Z<.3f && game.Z>.11f) { yaw=134; pitch=13; yield return Photo("Consignment"); }
            }
            yaw=180; yield return Photo("Flags");
            Debug.Log("District flag checked in player");
            Application.Quit(0);
        }
    }
}
