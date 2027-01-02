#if NW_TEST
namespace Nightwatch;

public partial class WatchMap
{
    internal void StartSeventhForTest()
    {
        lastHour=20;
        Dusk();
    }

    internal void BlockPack()
    {
        if(queuedBoss==null || approaches.Count!=3) throw new Exception("night 7 boss or routes missing");
        queuedBoss="Broodmother";
        PlanApproaches();
        var first=approaches[0];
        var entry=first.entry;
        foreach(var c in CellRect.WholeMap(map).EdgeCells)
            if(c.InHorDistOf(entry,8)) map.fogGrid.Refog(CellRect.SingleCell(c));
        int before=pending;
        for(int i=0;i<Rules.RerouteTicks;i+=30)
        {
            if(first.entry!=entry) throw new Exception("early pack redirect");
            AdmitWave();
            if(pending>=before || queuedBoss!="Broodmother" || packRemaining!=0)
                throw new Exception("pack blocked other arrivals or leaked onto another route");
        }
        if(first.entry==entry) throw new Exception("pack did not reroute");
        // Only the leader can fit until the save is reloaded.
        foreach(var c in CellRect.WholeMap(map).EdgeCells)
            if(c!=first.entry && c.InHorDistOf(first.entry,8)) map.fogGrid.Refog(CellRect.SingleCell(c));
        AdmitWave();
        if(queuedBoss!=null || packRemaining!=4) throw new Exception("partial pack");
    }

    internal void ResumePack()
    {
        if(packRemaining!=4 || !settlement.IsValid) throw new Exception("lost pack or guide");
        var entry=approaches[0].entry;
        foreach(var c in CellRect.WholeMap(map).EdgeCells)
            if(c.InHorDistOf(entry,8)) map.fogGrid.Unfog(c);
        for(int i=0;i<20 && packRemaining>0;i++)
        {
            AdmitWave();
            foreach(var h in Zombies.Where(p=>p.kindDef.defName=="NW_Animal_Husky"))
            {
                if(!h.Position.InHorDistOf(entry,8)) throw new Exception("hound used another route");
            }
        }
        if(packRemaining!=0 || Zombies.Count(p=>p.kindDef.defName=="NW_Animal_Husky")!=4 ||
            Zombies.Count(p=>NW.State(p).Boss)!=1) throw new Exception("pack changed on load");
    }
}

public partial class WatchGame
{
    static int survivalStage, returningId;
    void SurvivalProbe(Map map)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        void At(int hour) { AtHour(map,hour); w.MapComponentTick(); }
        void Reload()
        {
            survivalStage++;
            GameDataSaveLoader.SaveGame("Survival");
            step=-1;
            GameDataSaveLoader.LoadGame("Survival");
        }
        var home=map.Center+IntVec3.West*36;
        var lane=map.Center+IntVec3.East*42;
        void Move(Pawn pawn,IntVec3 cell) { pawn.Position=cell; pawn.Notify_Teleported(); }
        if(survivalStage==0)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            settings.mutantPercent=3;
            foreach(var c in CellRect.CenteredOn(lane,12).Concat(CellRect.CenteredOn(home,4)))
            {
                map.roofGrid.SetRoof(c,null);
                c.GetEdifice(map)?.Destroy();
                map.fogGrid.Unfog(c);
                map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
            }
            foreach(var c in CellRect.CenteredOn(home,3).EdgeCells.Append(lane+IntVec3.North*11))
            {
                var wall=ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.WoodLog);
                wall.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(wall,c,map);
            }
            map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
            At(19);
            w.night=5;
            At(20);
            Require(w.Count>0 && w.Zombies.All(p=>!NW.State(p).approaching),"ordinary night guidance");
            At(6);
            Require(w.rewards.Single().night==6,"night 6 survival");
            Find.WindowStack.WindowOfType<RewardWindow>().Close();
            AtHour(map,20);
            returningId=w.Zombies.First().thingIDNumber;
            w.StartSeventhForTest();
            Require(w.Zombies.All(z=>NW.State(z).drifting || w.AtOutskirts(z.Position)),"survivor missed guidance");
            Require(w.settlement.InHorDistOf(home,5),"outbuilding attracted horde");
            w.BlockPack();
            Require(w.Zombies.Any(p=>NW.State(p).approaching),"missing horde guidance");
            Note("Night 6 survival, night 7 boss, off-center base, blocked pack and independent arrivals passed");
            Reload();
            return;
        }
        if(survivalStage==1)
        {
            w.ResumePack();
            var boss=w.Zombies.Single(p=>NW.State(p).Broodmother);
            var listener=w.Zombies.Single(p=>p.thingIDNumber==returningId);
            Require(NW.State(listener).drifting,"survivor guidance lost on reload");
            Move(boss,lane);
            var guide=NW.State(boss);
            Require(guide.approaching && !guide.IsSearching,"guide lost on load");
            // Sample the real think tree on clear ground, without issuing jobs or moving the pawn.
            int toward=0;
            Rand.PushState(776);
            try
            {
                for(int i=0;i<100;i++)
                {
                    var stepJob=new Hunt().TryIssueJobPackage(boss,default).Job;
                    Require(!guide.IsSearching && stepJob.def!=JobDefOf.AttackMelee,"guidance created a target");
                    if(stepJob.def==JobDefOf.Goto &&
                        stepJob.targetA.Cell.DistanceToSquared(home)<lane.DistanceToSquared(home)) toward++;
                }
            }
            finally { Rand.PopState(); }
            Require(toward>75,"weak settlement direction");
            Move(boss,home+IntVec3.West*12);
            new Hunt().TryIssueJobPackage(boss,default);
            Require(!guide.approaching && !guide.IsSearching,"outskirts did not release guide");
            Note($"Quiet horde chose {toward}/100 inward steps and stopped guiding at outskirts");
            Move(boss,lane);
            Move(listener,home+IntVec3.West*10);
            w.Noise(lane+IntVec3.East,5);
            Require(NW.State(listener).heard==lane+IntVec3.East,"distant footstep");
            Note("Single pack restored and footstep shared");
            Reload();
            return;
        }
        if(survivalStage==3)
        {
            At(6);
            Require(w.rewards.Count==2 && w.rewards.Last().night==7,"downed survivor at dawn");
            Find.WindowStack.WindowOfType<RewardWindow>().Close();
            Reload();
            return;
        }
        var mother=w.Zombies.Single(p=>NW.State(p).Broodmother);
        var survivor=map.mapPawns.FreeColonistsSpawned.First();
        var far=w.Zombies.Single(p=>p.Position==home+IntVec3.West*10);
        var memory=NW.State(far);
        if(survivalStage==2)
        {
            w.Noise(lane+IntVec3.West*4,28);
            Require(memory.heard==lane+IntVec3.East,"cooldown lost on reload");
            foreach(var other in map.mapPawns.FreeColonistsSpawned.Skip(1).ToArray()) other.DeSpawn();
            Move(survivor,lane+IntVec3.North*5);
            AtHour(map,5);
            var job=new Hunt().TryIssueJobPackage(mother,default).Job;
            Require(job.targetA.Thing==survivor && memory.heard==survivor.Position,"shared sight");
            Move(survivor,home);
            Require(memory.heard==lane+IntVec3.North*5,"tracked a hidden colonist");
            HealthUtility.DamageUntilDowned(survivor);
            Require(survivor.Downed && !survivor.Dead,"downed survivor setup");
            Reload();
            return;
        }
        w.MapComponentTick();
        Require(w.rewards.Count==2 && w.rewards.Last().night==7,"duplicate dawn after reload");
        At(12);
        w.Noise(lane+IntVec3.East*4,5);
        Require(memory.heard==lane+IntVec3.East*4,"daytime relay");
        Require(new Hunt().TryIssueJobPackage(mother,default).Job.def==JobDefOf.Goto,"sunlight pursuit");
        At(20);
        Require(w.night==8 && w.ProbePending==0,"recovery");
        w.Noise(lane+IntVec3.West*4,28);
        Require(memory.heard==lane+IntVec3.West*4,"ordinary night relay");
        mother.Kill(null);
        At(6);
        w.Noise(lane,28);
        Require(!memory.Awake && w.rewards.Count==2,"dead mother or recovery reward");
        survivor.DeSpawn();
        At(20); At(6);
        Require(w.rewards.Count==2,"abandoned map reward");
        Note("Hive Mind cooldown, sight, escape, daylight, recovery, death and dawn eligibility passed");
        Note("DONE");step=-1;Root.Shutdown();
    }
}
#endif
