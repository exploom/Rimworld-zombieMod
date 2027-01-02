#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    static int expiry, heardId, originalQueue;
    static IntVec3 soundOrigin;
    void CompareFields(Map map)
    {
        var prior=new SoundField(map){useHeap=true};
        var current=new SoundField(map);
        foreach(int radius in new[]{5,16,28,40})
        {
            var center=map.Center;
            prior.Spread(center,radius);
            current.Spread(center,radius);
            foreach(var c in CellRect.CenteredOn(center,radius).ClipInsideMap(map))
                Require(prior.Cost(c)==current.Cost(c),"sound field mismatch at "+c);
            double Time(SoundField field)
            {
                var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int j=0;j<80;j++)field.Spread(center,radius);
                return timer.Elapsed.TotalMilliseconds;
            }
            for(int j=0;j<3;j++)
            {
                double a=0,b=0;
                if(j==1){b=Time(current);a=Time(prior);}
                else {a=Time(prior);b=Time(current);}
                Note($"Acoustics {radius} trial {j+1} heap {a:F2} buckets {b:F2} ms per 80 fields");
            }
        }
    }
    void HearingProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        if(reloading)
        {
            var listener=w.Zombies.Single(z=>z.thingIDNumber==heardId);
            var state=NW.State(listener);
            Require(state.heard==soundOrigin && state.alertUntil==expiry,"memory changed on load");
            Require(w.ProbePending==originalQueue && !w.ProbeEntry.IsValid,"blocked queue changed on load");
            foreach(var cell in CellRect.WholeMap(map).EdgeCells) map.fogGrid.Unfog(cell);
            Note($"Reload tick {NW.Now} local hour {GenLocalDate.HourInteger(map)}, {w.ProbePending} pending");
            for(int i=0;i<10;i++)
            {
                Find.TickManager.DebugSetTicksGame(NW.Now-NW.Now%30+30);
                w.MapComponentTick();
            }
            Require(w.ProbePending<originalQueue && w.ProbeApproaches.Length==3,
                $"failed delayed wave at {NW.Now}, queue {w.ProbePending} routes {w.ProbeApproaches.Length}");
            Note($"Blocked edge reopened with {w.ProbePending} pending of {originalQueue}. Memory restored.");
            Find.TickManager.DebugSetTicksGame(expiry+1);
            Require(!state.Awake,"memory failed to fade");
            int cursor=0;
            Require(w.NextRisen(ref cursor)==null,"tracker accessible at night");
            AtHour(map,6);
            w.MapComponentTick();
            Require(w.ProbePending==0 && w.rewards.Any(r=>r.night==7),"dawn survival reward");
            var first=w.NextRisen(ref cursor);
            Require(first!=null && w.NextRisen(ref cursor)!=first,"tracker failed to advance");
            map.fogGrid.Refog(CellRect.SingleCell(first.Position));
            Require(!w.Trackable(first),"revealed fogged survivor");
            first.Destroy();
            Require(!w.Trackable(first),"stale tracker");
            Note("Daylight, fog, despawn, queue expiry and dawn reward passed");
            Note("DONE");step=-1;Root.Shutdown();
            return;
        }
        CompareFields(map);
        Require(DefDatabase<JobDef>.GetNamed("Play_Horseshoes").driverClass==typeof(HorseshoeGame),"horseshoe driver");
        Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
        Find.Storyteller.Notify_DefChanged();
        AtHour(map,19); w.MapComponentTick();
        w.night=6;
        AtHour(map,20);
        var origin=map.Center+IntVec3.East*44;
        soundOrigin=origin;
        foreach(var c in CellRect.CenteredOn(origin,16))
        {
            map.roofGrid.SetRoof(c,null);
            c.GetEdifice(map)?.Destroy();
            map.fogGrid.Unfog(c);
            map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
        }
        Building Wall(IntVec3 c,ThingDef stuff)
        {
            var b=(Building)ThingMaker.MakeThing(ThingDefOf.Wall,stuff);
            b.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(b,c,map);
            return b;
        }
        var field=new SoundField(map);
        var outside=origin+IntVec3.East*7;
        int Cost() {field.Spread(origin,28);return field.Cost(outside);}
        int free=Cost();
        var stone=DefDatabase<ThingDef>.GetNamed("BlocksGranite");
        foreach(var c in CellRect.CenteredOn(origin,3).EdgeCells) Wall(c,stone);
        var entrance=origin+IntVec3.East*3;
        int sealedCost=Cost();
        entrance.GetEdifice(map).Destroy();
        var wood=Wall(entrance,ThingDefOf.WoodLog);
        int timber=Cost();
        wood.Destroy();
        var gate=(FortDoor)ThingMaker.MakeThing(NW.Def<ThingDef>("Shutter"));
        gate.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(gate,entrance,map);
        int open=Cost();
        Require(gate.Seal(),"test shutter stuck");
        int closed=Cost();
        gate.Destroy(); Wall(entrance,stone);
        foreach(var c in CellRect.CenteredOn(origin,4).EdgeCells) Wall(c,stone);
        int thick=Cost();
        Require(free==70 && open==free && closed>open && timber>free && sealedCost>timber && thick>sealedCost,"sound costs");
        Note($"Sound costs outdoors {free}, open {open}, shutter {closed}, timber {timber}, granite {sealedCost}, double {thick}");
        map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
        var p=map.mapPawns.FreeColonistsSpawned.First();
        p.Position=origin;
        p.Notify_Teleported();
        var z=NW.Spawn(map,outside,assault:true);
        heardId=z.thingIDNumber;
        var far=NW.Spawn(map,origin+IntVec3.West*32,assault:true);
        var r=NW.State(z);
        Job Next()=>new Hunt().TryIssueJobPackage(z,default).Job;
        Require(Next().def!=JobDefOf.AttackMelee && !r.Awake,"saw through wall");
        w.Noise(origin,8);
        Require(!r.Awake,"heard quiet throw through two walls");
        Require(p.GetComp<ShotNoise>()!=null,"missing shot callback");
        p.equipment.DestroyAllEquipment();
        var weapon=(ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_AssaultRifle"));
        p.equipment.AddEquipment(weapon);
        var verb=weapon.GetComp<CompEquippable>().PrimaryVerb;
        p.Notify_UsedVerb(p,verb);
        Require(r.Awake && r.heard==origin && !NW.State(far).Awake,"gunshot radius");
        int duration=r.alertUntil-NW.Now;
        Find.TickManager.DebugSetTicksGame(NW.Now+30);
        p.Notify_UsedVerb(p,verb);
        Require(r.alertUntil-NW.Now>duration,"burst persistence");
        var job=Next();
        Require(job.def==JobDefOf.AttackMelee && job.targetA.Thing is Building,"investigation did not breach");
        var shown=PawnGenerator.GeneratePawn(PawnKindDefOf.Villager,Faction.OfAncients);
        GenSpawn.Spawn(shown,outside+IntVec3.East*4,map);
        Require(Next().targetA.Thing==shown,"visible target should take priority");
        shown.Destroy();
        // Re-enter the dusk scheduling window on an actual 30-tick map update.
        AtHour(map,20);
        p.Notify_UsedVerb(p,verb);
        expiry=r.alertUntil;
        Note("Sight, quiet isolation, shooting, repeated shots, local breach and sight override passed");
        foreach(var c in CellRect.WholeMap(map).EdgeCells) map.fogGrid.Refog(CellRect.SingleCell(c));
        w.MapComponentTick();
        Note($"Dusk {GenLocalDate.HourInteger(map)} night {w.night}, pending {w.ProbePending}, entry {w.ProbeEntry}");
        originalQueue=w.ProbePending;
        Require(originalQueue>0 && !w.ProbeEntry.IsValid,"all edges blocked");
        reloading=true;
        GameDataSaveLoader.SaveGame("SoundTest");
        step=-1;
        GameDataSaveLoader.LoadGame("SoundTest");
    }
}
#endif
