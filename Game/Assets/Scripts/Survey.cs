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
            yield return new WaitForSecondsRealtime(.65f);
            yield return Photo("Title");
            StartVoyage(); yield return Photo("Arrival");
            quiet=true; pitch=27; trim=true;
            for(int i=0;i<Attachments.Length;i++)
            {
                previewHead=i; yield return Photo("Tool"+i);
            }
            quiet=false; previewHead=-1;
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
                    if(i==12 && port==42) { Show(Page.Workshop); yield return Photo("LateShop"); Show(Page.Field); }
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
            }
            yield return Photo("Finale");
            Debug.Log($"Complete: {game.Time:F1}s, {game.Ranks} purchases, {game.LifetimeSold} pressed");
            Application.Quit(0);
        }
    }
}
