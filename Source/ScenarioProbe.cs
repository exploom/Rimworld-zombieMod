#if NW_TEST
using System.Diagnostics;
namespace Nightwatch;

public partial class WatchGame
{
    internal static long huntTicks, mapTicks, relayTicks;
    internal static int pathJobs;
    readonly Stopwatch elapsed = new();
    int phase, week, closestApproach;
    readonly List<Thing> perimeter = new();

    void BuildProbeShelter(Map map)
    {
        // Fixed test perimeter. Never replace defenses or reset injuries between waves.
        foreach(var c in CellRect.CenteredOn(map.Center,5))
        {
            map.roofGrid.SetRoof(c,null);
            c.GetEdifice(map)?.Destroy();
            if(!c.Standable(map)) map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
        }
        int offset=0;
        foreach(var p in map.mapPawns.FreeColonistsSpawned.ToArray())
        {
            p.Position=map.Center+IntVec3.East*offset++;
            p.Notify_Teleported();
        }
        foreach(var (radius,kind) in new[]{(6,"Wall"),(7,"Retractable"),(8,"Wire")})
        {
            foreach(var c in CellRect.CenteredOn(map.Center,radius).EdgeCells)
            {
                c.GetEdifice(map)?.Destroy();
                if(!c.Standable(map)) map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
                var defense=ThingMaker.MakeThing(NW.Def<ThingDef>(kind));
                defense.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(defense,c,map);
                if(kind=="Retractable") Require(defense.TryGetComp<FortDevice>().Perform(FortOrder.Raise),"raise perimeter");
                perimeter.Add(defense);
            }
        }
        // Provision the sealed shelter once. Let defenders eat and sleep normally.
        foreach(var c in CellRect.CenteredOn(map.Center,5))
            map.roofGrid.SetRoof(c,RoofDefOf.RoofConstructed);
        for(int i=0;i<3;i++)
        {
            var bed=ThingMaker.MakeThing(ThingDefOf.Bed,ThingDefOf.WoodLog);
            bed.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(bed,map.Center+new IntVec3(2*i-2,0,3),map);
            var meals=ThingMaker.MakeThing(ThingDefOf.MealSurvivalPack);
            meals.stackCount=5;
            GenPlace.TryPlaceThing(meals,map.Center+new IntVec3(2*i-2,0,-3),map,ThingPlaceMode.Near);
        }
        map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
        Require(map.mapPawns.FreeColonistsSpawned.All(p=>p.GetRoom()!=null),"invalid shelter");
        var attacker=NW.Spawn(map,map.Center+IntVec3.East*3,assault:true);
        attacker.jobs.StartJob(JobMaker.MakeJob(JobDefOf.AttackMelee,perimeter[0]));
        var jaw=attacker.RaceProps.body.AllParts.Single(p=>p.def.defName=="Jaw");
        attacker.health.AddHediff(HediffDefOf.MissingBodyPart,jaw);
        NW.State(attacker).Notify_PawnPostApplyDamage(new DamageInfo(DamageDefOf.Cut,10),10);
        var wait=new Hunt().TryIssueJobPackage(attacker,default).Job;
        Require(attacker.CurJobDef!=JobDefOf.AttackMelee && wait.def==NW.Def<JobDef>("QuietWait"),"jawless attack");
        attacker.jobs.StartJob(wait);
        Require(attacker.jobs.curDriver is QuietWait,"jawless auto-attack");
        for(int tick=0;tick<120;tick++)
        {
            Find.TickManager.DoSingleTick();
            Require(attacker.jobs.curDriver is not JobDriver_Wait,"auto-attack during idle transition");
        }
        attacker.Destroy();
        Note("Loss of the last melee attack interrupted the breach job");
        Note($"Prepared {perimeter.Count} defenses around the colonists");
    }

    static void AtHour(Map map,int hour)
    {
        int t = NW.Now - GenLocalDate.DayTick(map) + hour*Rules.Hour + 90;
        if (t<=NW.Now) t+=Rules.Day;
        Find.TickManager.DebugSetTicksGame(t-t%30);
    }

    static readonly int[] ScaleCounts={300,500,1000,1500};
    static string CrowdKind(int i) => i==0 ? Rules.Bosses[0] : i%30==29 ? Rules.Mutants[(i/30)%Rules.Mutants.Length] : "Risen";
    void ScaleProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var watch=map.GetComponent<WatchMap>();
        if(n==0)
        {
            settings.limit=1500;
            AtHour(map,21);
            BuildProbeShelter(map);
        }
        // One map, one sealed base. Clear only test attackers between samples.
        int count=ScaleCounts[phase/2];
        if(phase%2==0)
        {
            AtHour(map,21);
            var cells=GenRadial.RadialCellsAround(map.Center,48,false)
                .Where(c=>!c.InHorDistOf(map.Center,14) && c.Standable(map) && !c.Fogged(map)
                    && c.GetFirstPawn(map)==null).Take(count).ToArray();
            Require(cells.Length==count,"scale cells");
            bool hive=GenCommandLine.CommandLineArgPassed("nw-hive");
            Rand.PushState(9721);
            try { for(int i=0;i<count;i++) NW.Spawn(map,cells[i],assault:true,kind:i==0 && hive ? "Broodmother" : CrowdKind(i),waveNight:21); }
            finally { Rand.PopState(); }
            Note($"Scale ready {count}");
        }
        else AtHour(map,7);
        elapsed.Restart();
        double worst=0;
        double slowestReport=0, slowestHunt=0, slowestMap=0, slowestRelay=0;
        int slowest=0;
        var times=new double[240];
        var stats=new (int gc,int gen2,int jobs,double sound,double hunt,double map,double relay,long kb,int deaths)[times.Length];
        bool shots=GenCommandLine.CommandLineArgPassed("nw-shots") && phase%2==0;
        var source=shots && GenCommandLine.CommandLineArgPassed("nw-hive") ?
            watch.Zombies.Single(z=>NW.State(z).Broodmother).Position : map.Center;
        for(int i=0;i<240;i++)
        {
            huntTicks=mapTicks=relayTicks=0;
            int gc=GC.CollectionCount(0),gen2=GC.CollectionCount(2),alive=watch.Count;
            long memory=GC.GetTotalAllocatedBytes(false);
            pathJobs=0;
            long before=Stopwatch.GetTimestamp();
            if(shots && i%15==0) watch.Noise(source,28);
            double soundMs=Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            slowestReport=Math.Max(slowestReport,soundMs);
            Find.TickManager.DoSingleTick();
            double factor=1000d/Stopwatch.Frequency;
            slowestHunt=Math.Max(slowestHunt,factor*huntTicks);
            slowestMap=Math.Max(slowestMap,factor*mapTicks);
            slowestRelay=Math.Max(slowestRelay,factor*relayTicks);
            double ms=Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            times[i]=ms;
            stats[i]=(GC.CollectionCount(0)-gc,GC.CollectionCount(2)-gen2,pathJobs,soundMs,factor*huntTicks,
                factor*mapTicks,factor*relayTicks,(GC.GetTotalAllocatedBytes(false)-memory)/1024,alive-watch.Count);
            if(ms>worst) { worst=ms; slowest=i; }
        }
        elapsed.Stop();
        var s=stats[slowest];
        Note($"Slow tick {count} #{slowest} sound {s.sound:F2} relay {s.relay:F2} hunt {s.hunt:F2} map {s.map:F2} ms, {s.jobs} orders, {s.deaths} removed, {s.kb} KiB allocated, GC {s.gc}/{s.gen2}, over 100ms {times.Count(t=>t>100)}");
        Array.Sort(times);
        Note($"Peaks at {count} in ms · sound {slowestReport:F2} incl relay {slowestRelay:F2}, hunt decisions {slowestHunt:F2}, watch tick {slowestMap:F2}");
        Note($"Scale {count} {(shots?"gunfire":phase%2==0?"siege":"dawn")} {elapsed.Elapsed.TotalMilliseconds/240:F2} ms/tick, median {times[120]:F2}, p99 {times[237]:F2}, worst {worst:F1} ms at tick {slowest}, {watch.Count} active");
        if(++phase%2==0) foreach(var z in watch.Zombies.ToArray()) z.Destroy();
        if(phase==ScaleCounts.Length*2) { Note("DONE");step=-1;Root.Shutdown(); }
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
                for(int i=0;i<300;i++) NW.Spawn(map,cells[i],assault:true,waveNight:21);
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
        // Run bounded batches so the headless frame rate and combat slowdown
        // don't determine how much of each attack the test observes.
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        bool full=GenCommandLine.CommandLineArgPassed("nw-full");
        Require(n<11000,"campaign timeout");
        if(n==0)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            settings.limit=500;
            settings.mutantPercent=3;
            if(full) BuildProbeShelter(map);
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
            int sizeAtDusk=watch.Count+watch.ProbePending;
            Require(watch.night==target && sizeAtDusk>survivors && sizeAtDusk<=settings.limit,"horde scheduling");
            Note($"Night {target}: {survivors} survivors + {sizeAtDusk-survivors} incoming, wealth {map.PlayerWealthForStoryteller:F0}, entry {watch.ProbeEntry}");
            initialTime=NW.Now;
            closestApproach=int.MaxValue;
            phase=1;
            return;
        }
        for(int tick=0;tick<10;tick++) {
            if(phase==1 && GenCommandLine.CommandLineArgPassed("nw-noisy") && (NW.Now-initialTime)%600==0)
                watch.Broadcast(map.Center,40,true);
            Find.TickManager.DoSingleTick();
        }
        if(phase==1)
        {
            foreach(var pawn in map.mapPawns.AllPawnsSpawned)
                if(NW.Undead(pawn)) closestApproach=Math.Min(closestApproach,pawn.Position.DistanceToSquared(map.Center));
            if(NW.Now-initialTime<(full?25000:3600)) return;
            Require(watch.ProbePending==0,"undelivered horde");
            Note($"Night {watch.night} after {NW.Now-initialTime} ticks: {watch.Count} risen, closest to center {Math.Sqrt(closestApproach):F1} cells, " +
                $"{map.mapPawns.FreeColonistsSpawnedCount} colonists, {map.mapPawns.FreeColonistsSpawned.Count(p=>p.Downed)} downed");
            if(full)
            {
                Note($"Results {watch.lastReport} rewards {watch.rewards.Count}, meals left {map.listerThings.ThingsOfDef(ThingDefOf.MealSurvivalPack).Sum(t=>t.stackCount)}");
                Note($"Perimeter: {perimeter.Count(t=>t.Destroyed)} destroyed, {perimeter.Count(t=>!t.Destroyed && t.HitPoints<t.MaxHitPoints)} damaged");
                foreach(var p in map.mapPawns.FreeColonistsSpawned.Where(p=>p.Downed))
                    Note($"Downed {p.LabelShort}: "+string.Join(", ",p.health.hediffSet.hediffs.Select(h=>h.def.defName)));
            }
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
