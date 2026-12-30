#if NW_TEST
using UnityEngine;
namespace Nightwatch;

public partial class WatchGame
{
    readonly System.Diagnostics.Stopwatch frames = new();
    void DrawLoadProbe(Map map,int n)
    {
        // Use the same sequence for the old and new builds. Pause simulation
        // to measure just the cost of drawing the same crowd at two zooms.
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        int phase=n/160, frame=n%160;
        if(phase==8) { Note("DONE");step=-1;Root.Shutdown();return; }
        int count=ScaleCounts[phase/2];
        float size=phase%2==0?24f:12f;
        if(frame==0)
        {
            Rand.PushState(4753+phase);
            try
            {
                if(n==0)
                {
                    settings.limit=1500;
                    Find.CameraDriver.config.sizeRange=new FloatRange(2f,60f);
                    Find.TickManager.DebugSetTicksGame(NW.Now+Rules.Day+12*Rules.Hour-GenLocalDate.DayTick(map));
                    foreach(var cell in CellRect.CenteredOn(map.Center,21))
                    {
                        cell.GetEdifice(map)?.Destroy();
                        map.roofGrid.SetRoof(cell,null);
                        map.terrainGrid.SetTerrain(cell,TerrainDefOf.Concrete);
                    }
                }
                for(int i=map.GetComponent<WatchMap>().Count;i<count;i++)
                {
                    var cell=map.Center+GenRadial.RadialPattern[i];
                    var z=NW.Spawn(map,cell,kind:CrowdKind(i),waveNight:21);
                    z.Rotation=new Rot4(i%4);
                }
                Require(map.GetComponent<WatchMap>().Count==count,"wrong crowd size");
            }
            finally {Rand.PopState();}
            Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(),size);
            Messages.Clear();
        }
        if(frame==20) ScreenshotTaker.TakeNonSteamShot("Crowd"+phase);
        if(frame==39) frames.Restart();
        if(frame==159)
        {
            frames.Stop();
            Note($"Crowd {count} zoom {Find.CameraDriver.RootSize:F2} {120/frames.Elapsed.TotalSeconds:F1} FPS, {frames.Elapsed.TotalMilliseconds/120:F2} ms/frame");
        }
    }
}
#endif

