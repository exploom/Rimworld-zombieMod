#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    static int scoutId,farId;
    static IntVec3 area;
    void DecoyProbe(Map map,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        var home=map.Center+IntVec3.West*32;
        var target=home+IntVec3.East*12;
        void Ticks(int count) { for(int i=0;i<count;i++) Find.TickManager.DoSingleTick(); }
        void At(int h) { AtHour(map,h); w.MapComponentTick(); }
        void Story(StorytellerDef def)
        {
            Find.Storyteller.def=def;
            Find.Storyteller.Notify_DefChanged();
        }
        if(reloading)
        {
            if(n>0)
            {
                if(n==35) { Messages.Clear(); ScreenshotTaker.TakeNonSteamShot("Sound"); }
                if(n==55) { Note("DONE");step=-1;Root.Shutdown(); }
                return;
            }
            var scout=map.mapPawns.FreeColonistsSpawned.Single(p=>p.thingIDNumber==scoutId);
            var far=NW.State(w.Zombies.Single(z=>z.thingIDNumber==farId));
            var device=w.fort.Single(d=>d.Decoy);
            Require(scout.inventoryStock.GetDesiredCountForGroup(ShotNoise.Stock)==3 &&
                    scout.inventory.Count(ShotNoise.Supply)==2,"inventory changed");
            Require(far.HasBearing && far.bearing==area && !far.IsSearching,"direction lost or sharpened");
            Require(device.receiver && device.Busy && !device.ArmDecoy(0),"lost mode or cooldown");
            device.Power.PowerOn=true;
            Find.TickManager.DebugSetTicksGame(NW.Now+610);
            device.CompTick();
            Require(device.Power.PowerOutput==-1000,"maximum draw");
            device.Power.PowerOn=false;
            Ticks(2);
            Note("Saved inventory, distant bearing, timer and maximum power passed");
            if(GenCommandLine.CommandLineArgPassed("nw-display"))
            {
                CameraJumper.TryJump(device.parent);
                Find.WindowStack.Add(new SoundPreview(map,device.parent.Position,12));
                return;
            }
            Note("DONE");step=-1;Root.Shutdown();return;
        }
        var other=DefDatabase<StorytellerDef>.AllDefs.First(s=>s.defName=="Cassandra");
        Story(NW.Def<StorytellerDef>("Mara"));
        At(19);
        var lane=map.Center+IntVec3.East*64;
        foreach(var c in CellRect.CenteredOn(home,20).Concat(CellRect.CenteredOn(lane,12)))
        {
            map.roofGrid.SetRoof(c,null);
            c.GetEdifice(map)?.Destroy();
            map.fogGrid.Unfog(c);
            map.terrainGrid.SetTerrain(c,TerrainDefOf.Concrete);
        }
        map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
        var p=map.mapPawns.FreeColonistsSpawned.First(x=>!x.Downed);
        scoutId=p.thingIDNumber;
        void Reset()
        {
            p.Position=home;
            p.Notify_Teleported();
            p.jobs.StopAll();
        }
        Reset();
        var stack=ThingMaker.MakeThing(ShotNoise.Supply);
        stack.stackCount=5;
        GenSpawn.Spawn(stack,home+IntVec3.North*4,map);
        stack.SetForbidden(false);
        p.inventoryStock.SetCountForGroup(ShotNoise.Stock,3);
        p.mindState.nextInventoryStockTick=0;
        var take=new JobGiver_TakeForInventoryStock().TryIssueJobPackage(p,default).Job;
        Require(take?.targetA.Thing==stack && take.count==3,"missing restock job");
        p.jobs.StartJob(take,JobCondition.InterruptForced);
        ShotNoise.SetTarget(p,0);
        Ticks(3);
        Require(p.CurJobDef!=JobDefOf.TakeCountToInventory && stack.stackCount==5 && p.inventory.Count(stack.def)==0,
            $"obsolete restock {p.CurJob}, forced {p.CurJob?.playerForced}, target {p.inventoryStock.GetDesiredCountForGroup(ShotNoise.Stock)}, stack {stack.stackCount}");
        Reset();
        p.inventoryStock.SetCountForGroup(ShotNoise.Stock,3);
        p.mindState.nextInventoryStockTick=0;
        take=new JobGiver_TakeForInventoryStock().TryIssueJobPackage(p,default).Job;
        p.jobs.StartJob(take,JobCondition.InterruptForced);
        Ticks(140);
        Require(p.inventory.Count(stack.def)==3 && stack.stackCount==2,"supply count");
        p.drafter.Drafted=true;
        Reset();
        Require(ShotNoise.CanThrow(p,target),"throw disabled");
        var weapon=p.equipment.Primary;
        var toss=NW.Def<JobDef>("Toss");
        p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(toss,target));
        Ticks(5);
        p.jobs.StopAll();
        Require(p.inventory.Count(stack.def)==3,"cancel cost");
        p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(toss,target));
        Ticks(125);
        var rings=map.listerThings.ThingsOfDef(NW.Def<ThingDef>("Ringing"));
        Require(rings.Count==1 && rings[0].Position==target && p.inventory.Count(stack.def)==2 &&
            p.equipment.Primary==weapon,$"throw failed {rings.Count} items {p.inventory.Count(stack.def)} job {p.CurJob}");
        Note("Stopped obsolete pickup, restocked three, cancelled without cost, threw one and kept weapon");
        Ticks(340);
        Require(rings.Count==0,"lure did not expire");
        FortDevice Place(string id,IntVec3 c)
        {
            var thing=ThingMaker.MakeThing(NW.Def<ThingDef>(id));
            thing.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(thing,c,map);
            return thing.TryGetComp<FortDevice>();
        }
        var d=Place("Decoy",home+IntVec3.North*3);
        var console=Place("Console",home+IntVec3.West*4);
        Require(d.Perform(FortOrder.Wind),"wind");
        Ticks(610);
        Require(d.Busy && d.Power.PowerOutput==0,"mechanical pulse");
        Ticks(910);
        Require(!d.Busy,"mechanical finish");
        Find.ResearchManager.FinishProject(NW.Def<ResearchProjectDef>("Automation"),doCompletionLetter:false);
        Require(d.Perform(FortOrder.Receiver) && !d.ArmDecoy(1),"unpowered remote");
        Note("Mechanical timer and offline command rejection passed");
        for(int level=0;level<2;level++)
        {
            console.Power.PowerOn=d.Power.PowerOn=true;
            Require(d.ArmDecoy(level),"electronic trigger");
            Find.TickManager.DebugSetTicksGame(NW.Now+600);
            d.CompTick();
            Require(d.Power.PowerOutput==-Rules.DecoyWatts(level),"electronic power draw");
            Find.TickManager.DebugSetTicksGame(NW.Now+1200);
            d.CompTick();
            Require(d.Busy && d.Power.PowerOutput==-10,"electronic cooldown");
            Find.TickManager.DebugSetTicksGame(NW.Now+Rules.DecoyCooldown(level));
            Require(!d.Busy,"cooldown expiry");
        }
        Note("Low and medium power draws, standby and cooldowns passed");
        console.Power.PowerOn=d.Power.PowerOn=true;
        Require(d.CanTrigger && d.ArmDecoy(2),"maximum unavailable");
        Find.TickManager.DebugSetTicksGame(NW.Now+1800+Rules.DecoyCooldown(2));
        d.CompTick();
        console.Power.PowerOn=false;
        Require(!d.CanTrigger && d.Perform(FortOrder.Wind) && d.DecoyStatus.Contains("28 tiles") &&
            !d.DecoyStatus.Contains("whole map"),"manual range after maximum");
        Find.TickManager.DebugSetTicksGame(NW.Now+600);
        d.CompTick();
        Require(d.DecoyStatus.Contains("Hand-wound") && d.Power.PowerOutput==-10,"receiver standby");
        Find.TickManager.DebugSetTicksGame(NW.Now+900);
        d.CompTick();
        Note("Manual range after Maximum and console outage passed");
        At(19);
        w.night=7;
        Story(other);
        w.MapComponentTick();
        var distant=NW.Spawn(map,lane);
        var state=NW.State(distant);
        farId=distant.thingIDNumber;
        At(21);
        Story(NW.Def<StorytellerDef>("Mara"));
        w.MapComponentTick();
        Require(!w.AwaitingDawn,"late reactivation");
        At(6);
        Require(w.rewards.Count==0,"unearned reward");
        Note("Mara return after dark did not reopen night 7");
        At(19);
        settings.limit=10;
        w.night=13;
        for(int j=0;j<9;j++) NW.Spawn(map,CellFinder.RandomClosewalkCellNear(distant.Position,map,12));
        Require(w.Estimate(14)==0 && w.Forecast.Contains("~10 total"),"full cap estimate");
        At(20);
        Require(w.ProbePending==0 && w.Zombies.All(z=>NW.State(z).drifting),"idle horde at cap");
        var walk=new Hunt().TryIssueJobPackage(distant,default).Job;
        Require(walk.def==JobDefOf.Goto && walk.locomotionUrgency==LocomotionUrgency.Walk,
            $"slow movement {walk}, {walk.locomotionUrgency}, {state.IsSearching}, {state.drifting}");
        var preview=new SoundPreview(map,target,12);
        Require(preview.cells.Count>0 && !state.Awake && !state.HasBearing,"preview caused noise");
        GenExplosion.DoExplosion(target,map,1.9f,DamageDefOf.Smoke,null,0);
        w.FlushBattleSounds();
        Require(!state.HasBearing,"smoke caused blast");
        GenExplosion.DoExplosion(target,map,1.9f,DamageDefOf.Bomb,null,5);
        w.FlushBattleSounds();
        Require(state.HasBearing && state.bearing!=target && !state.IsSearching,"blast precision");
        area=state.bearing;
        Note("Capped horde, walking pace, preview isolation, smoke and blast passed");
        console.Power.PowerOn=d.Power.PowerOn=true;
        Require(d.ArmDecoy(2) && !d.ArmDecoy(0),"maximum activation");
        reloading=true;
        GameDataSaveLoader.SaveGame("DecoyTest");
        step=-1;
        GameDataSaveLoader.LoadGame("DecoyTest");
    }

    void CalendarProbe(Map map)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        var w=map.GetComponent<WatchMap>();
        if(week==0)
        {
            Find.Storyteller.def=NW.Def<StorytellerDef>("Mara");
            Find.Storyteller.Notify_DefChanged();
            BuildProbeShelter(map);
            settings.limit=GenCommandLine.CommandLineArgPassed("nw-low") ? 40 : 500;
        }
        void At(int h) { AtHour(map,h); w.MapComponentTick(); }
        At(19);
        int present=w.Count;
        int estimate=w.Estimate(++week);
        At(20);
        Require(w.night==week && w.Count+w.ProbePending==present+estimate,"forecast mismatch");
        int before=w.rewards.Count;
        for(int i=0;i<600;i++)
        {
            if(i==200 && GenCommandLine.CommandLineArgPassed("nw-noisy")) w.Broadcast(map.Center,40,true);
            Find.TickManager.DoSingleTick();
        }
        At(6);
        Find.WindowStack.WindowOfType<RewardWindow>()?.Close();
        Require(w.ProbePending==0 && (Rules.Scheduled(week) || w.rewards.Count==before),"dawn rules");
        Note($"Night {week} · {present} here + {estimate} expected, {w.Count} at dawn, {w.rewards.Count} rewards");
        if(Rules.Horde(week)) Note(w.lastReport.Replace("\n"," "));
        if(week==21) {Note("DONE");step=-1;Root.Shutdown();}
    }
}
#endif
