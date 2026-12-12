using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Scripting;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        // Isolated render workloads. Never read the player's voyage or persist
        // the pilot. Warm up batches and UI caches before measuring frames.
        IEnumerator ProfileRun()
        {
            Debug.Log($"PROFILE {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType}");
            var samples=new double[240];
            IEnumerator Frames(string name,Action simulate=null) {
                for(int f=0;f<48;f++) yield return null;
                GC.Collect();
                yield return null;
                // Mono player builds can return zero for the per-thread counter.
                // Sample total managed heap growth over this short window.
                var oldMode=GarbageCollector.GCMode;
                GarbageCollector.GCMode=GarbageCollector.Mode.Disabled;
                long bytes=GC.GetTotalMemory(false);
                double prev=Time.realtimeSinceStartupAsDouble;
                for(int f=0;f<samples.Length;f++) {
                    simulate?.Invoke();
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;
                    samples[f]=(now-prev)*1000;
                    prev=now;
                }
                long used=GC.GetTotalMemory(false)-bytes;
                GarbageCollector.GCMode=oldMode;
                Array.Sort(samples);
                Debug.Log($"BENCH {name} p50={samples[120]:F3} p95={samples[228]:F3} p99={samples[237]:F3} ms heap={used/samples.Length} B/frame");
            }
            StartVoyage();
            yield return Frames("start");
            var pilot=new Pilot();
            yield return Frames("mow",()=>{
                for(int t=0;t<2;t++) {
                    var input=pilot.Drive(game);
                    trim=input.Trim; pull=input.Pull; yaw=input.Heading;
                    game.Step(input);
                }
            });
            Show(Page.Chart); worldMap=true;
            yield return Frames("chart");
            Orders(0); yield return Frames("orders");
            Show(Page.Field);
            var trip=new Crossing(53);
            for(int i=0;i<18000 && !trip.Drive(game);i++) if(i%400==0) yield return null;
            if(game.Port!=53) { Debug.LogError("Profile crossing stalled"); Application.Quit(3); yield break; }
            LoadPort(); Show(Page.Field);
            yaw=0; pitch=18;
            yield return Frames("last");
            Show(Page.Chart);
            yield return Frames("meadowMap");
            Show(Page.Field);
            eco=true; QualitySettings.antiAliasing=0;
            harbor.Release(); harbor=new Harbor(game,true);
            yield return Frames("eco");
            var back=new Crossing(0);
            for(int i=0;i<1000 && !game.Afloat;i++) back.Drive(game);
            if(!game.Afloat) { Debug.LogError("Profile boarding stalled"); Application.Quit(4); yield break; }
            yaw=game.Course;
            yield return Frames("sea",()=>{game.Helm(0,1,true);game.Helm(0,1,true);});
            Debug.Log("PROFILE complete");
            Application.Quit(0);
        }
    }
}
