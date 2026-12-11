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
            quiet=true; pitch=27; trim=true;
            for(int i=0;i<Attachments.Length;i++)
            {
                previewHead=i; yield return Photo("Tool"+i);
            }
            quiet=false; previewHead=-1;
            Show(Page.Workshop); yield return Photo("Store");
            Show(Page.Bagging); yield return Photo("Bagging"); Inspect();
            exhibit=1; yield return Photo("Workbench");
            paintPreview=1; yield return Photo("Paint");
            paintPreview=0;
            exhibit=3; orbitAngle=204; orbitTilt=32; yield return Photo("Vacuum");
            Show(Page.Field);
            pace=tapTools=true; TrackPatch(); yield return Photo("Guide");
            if(!eco) {
                harbor.Release(); harbor=new Harbor(game,true);
                yield return Photo("Eco");
                harbor.Release(); harbor=new Harbor(game,false);
            }
            Show(Page.Chart); yield return Photo("Tracker");
            Show(Page.Pause); yield return Photo("Settings");
            if(trim || pull || moving) { Debug.LogError("Paused with a tool running"); Application.Quit(6); yield break; }
            Show(Page.Field); pace=tapTools=false; focusBed=-1;
            // Compare the same swath before and after collection.
            raised=true; lift=1; trim=true; pull=false; yaw=0; pitch=28; quiet=true;
            for(int i=0;i<77;i++) {
                game.Step(new Controls {Z=1,Trim=true});
                if(i%2==0) yield return null;
                if(i==39) yield return Photo("Spray");
            }
            trim=false;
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
            game=new Voyage(); LoadPort();
            // Exercise the physical dial with actual harvested cargo.
            var tester=new Pilot();
            bool halfChecked=false;
            for(int i=0;i<800 && game.Bag<game.Capacity;i++) {
                game.Step(tester.Drive(game));
                if(i%4==0) yield return null;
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
            Debug.Log($"Full dial {game.Bag}/{game.Capacity} angle {needle.localEulerAngles.z}");
            if(!halfChecked || game.Bag!=game.Capacity || !DialOK())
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
                    Show(Page.Field); yaw=180; pitch=14;
                    var trip=new Crossing(port);
                    bool crossed=false, boarded=false;
                    for(int t=0;t<18000 && !crossed;t++)
                    {
                        crossed=trip.Drive(game);
                        if(!boarded && game.Afloat) {
                            boarded=true; Show(Page.Field); yaw=game.Course;
                            if(port==1) {
                                yield return Photo("Embarked");
                                Show(Page.Chart); yield return Photo("Ocean"); Show(Page.Field);
                            }
                        }
                        if(port==1) {
                            if(t==175) yield return Photo("Pier");
                            if(t==394) {yaw=game.Course; yield return Photo("Cruise");}
                            if(game.Afloat && game.Dock<0 && game.BoatX>97 && game.BoatZ>-52 && t%16==0)
                            {yaw=game.Course; yield return Photo("Approach");}
                        }
                        if(t%(port==1 ? 16 : 220)==0) yield return null;
                    }
                    if(!crossed || game.Port!=port) { Debug.LogError("Crossing failed"); Application.Quit(3); yield break; }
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
                    if(i==27 && port==14) { Show(Page.Chart); yield return Photo("TallMap"); Show(Page.Field); }
                    if(i==27 && port==53) { Show(Page.Chart); yield return Photo("LastMap"); Show(Page.Field); }
                    if(i==18 && port==4) { yaw=game.Heading-39; pitch=7; yield return new WaitForSecondsRealtime(.74f); yield return Photo("Courier"); }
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
                if(port==0) yield return Photo("Beacon");
                if(port==8) yield return Photo("Glass");
                if(port==31) yield return Photo("Frost");
            }
            Debug.Log($"Meadow shared vertices {Meadow.SharedVertices} across all ports");
            yield return Photo("Finale");
            yield return new WaitForSecondsRealtime(1.25f);
            yield return Photo("Return");
            Debug.Log($"Complete: {game.Time:F1}s, {game.Ranks} ranks, {game.Bagger} add-ons, {game.LifetimeSold} pressed");
            Application.Quit(0);
        }
    }
}
