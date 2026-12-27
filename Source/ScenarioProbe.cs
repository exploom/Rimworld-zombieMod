#if NW_TEST
using System.Diagnostics;
namespace Nightwatch;

public partial class WatchGame
{
    readonly Stopwatch elapsed = new();
    int phase, week, sizeAtDusk, closestApproach;

    static void AtHour(Map map,int hour)
    {
        int t = NW.Now - GenLocalDate.DayTick(map) + hour*Rules.Hour + 90;
        if (t<=NW.Now) t+=Rules.Day;
        Find.TickManager.DebugSetTicksGame(t-t%30);
    }

    void LoadProbe(Map map,int n)
    {
        var watch=map.GetComponent<WatchMap>();
        Find.TickManager.CurTimeSpeed=TimeSpeed.Ultrafast;
        if(n==0)
        {
            AtHour(map,21);
            settings.limit=300;
            var cells=GenRadial.RadialCellsAround(map.Center,55,false)
                .Where(c=>!c.InHorDistOf(map.Center,30) && c.InBounds(map) && c.Standable(map) &&
                    !c.Fogged(map) && c.GetFirstPawn(map)==null && map.reachability.CanReachColony(c))
                .Take(390).ToArray();
            Require(cells.Length==390,"not enough walkable cells");
            for(int i=0;i<300;i++) NW.Spawn(map,cells[i],assault:true);
            Require(watch.Count==300,"wave population");
            for(int i=300;i<390;i++)
            {
                var cow=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Cow"));
                GenSpawn.Spawn(cow,cells[i],map);
                if(i>=360) continue;
                Fever.Infect(cow,null);
                cow.Kill(null);
            }
            Require(dead.Count==60,"outbreak timers");
            foreach(var timer in dead) timer.due=NW.Now;
            CheckDead();
            Require(watch.Count==360 && map.mapPawns.AllPawnsSpawned.Count(NW.Beast)==60,"over-cap conversion");
            Note("Load start: 300 attackers, 60 reanimated cows and 30 exposed cows");
            initialTime=NW.Now;
        }
        Require(n<200000,"benchmark timeout");
        if(NW.Now-initialTime<180) return;
        if(!elapsed.IsRunning)
        {
            initialTime=NW.Now;
            elapsed.Start();
            return;
        }
        int ticks=NW.Now-initialTime;
        if(ticks<900) return;
        elapsed.Stop();
        int infected=map.mapPawns.AllPawnsSpawned.Count(p=>p.health.hediffSet.hediffs.Any(h=>h is Fever));
        Note($"Load {ticks} ticks in {elapsed.Elapsed.TotalSeconds:F2}s ({ticks/elapsed.Elapsed.TotalSeconds:F1} ticks/s), " +
            $"game mean {Find.TickManager.MeanTickTime:F2} ms/tick, {watch.Count} risen, {infected} living infected");
        Note("DONE");step=-1;Root.Shutdown();
    }

    void WeeksProbe(Map map,int n)
    {
        var watch=map.GetComponent<WatchMap>();
        Find.TickManager.CurTimeSpeed=TimeSpeed.Ultrafast;
        Require(n<400000,"campaign timeout");
        if(n==0)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            settings.limit=100;
            settings.mutantPercent=3;
            Note($"Campaign start: {map.mapPawns.FreeColonistsSpawnedCount} colonists, threat {Find.Storyteller.difficulty.threatScale}");
        }
        if(phase==0)
        {
            // Skip the intervening nights. Keep survivors, injuries, wealth and structures.
            int target=7*++week;
            watch.night=target-1;
            AtHour(map,19);
            watch.MapComponentTick();
            int survivors=watch.Count;
            AtHour(map,20);
            watch.MapComponentTick();
            sizeAtDusk=watch.Count+watch.ProbePending;
            Require(watch.night==target && sizeAtDusk>survivors && sizeAtDusk<=settings.limit,"horde scheduling");
            Note($"Night {target}: {survivors} survivors + {sizeAtDusk-survivors} incoming, wealth {map.PlayerWealthForStoryteller:F0}, entry {watch.ProbeEntry}");
            initialTime=NW.Now;
            closestApproach=int.MaxValue;
            phase=1;
            return;
        }
        if(phase==1)
        {
            if(n%10==0)
                foreach(var pawn in map.mapPawns.AllPawnsSpawned)
                    if(NW.Undead(pawn)) closestApproach=Math.Min(closestApproach,pawn.Position.DistanceToSquared(map.Center));
            if(NW.Now-initialTime<3600) return;
            Require(watch.ProbePending==0,"undelivered horde");
            Note($"Night {watch.night} after {NW.Now-initialTime} ticks: {watch.Count} risen, closest to center {Math.Sqrt(closestApproach):F1} cells, " +
                $"{map.mapPawns.FreeColonistsSpawnedCount} colonists, {map.mapPawns.FreeColonistsSpawned.Count(p=>p.Downed)} downed");
            AtHour(map,12);
            watch.MapComponentTick();
            initialTime=NW.Now;
            phase=2;
            return;
        }
        if(NW.Now-initialTime<1600) return;
        AtHour(map,20);
        int before=watch.Count;
        watch.MapComponentTick();
        Require(watch.night==week*7+1 && watch.ProbePending==0 && watch.Count==before &&
            map.mapPawns.AllPawnsSpawned.Where(NW.Undead).All(p=>!NW.State(p).assault),"recovery night");
        Note($"Recovery {watch.night}: {watch.Count} survivors, no new wave");
        phase=0;
        if(week<3) return;
        Note("DONE");step=-1;Root.Shutdown();
    }
}
#endif
