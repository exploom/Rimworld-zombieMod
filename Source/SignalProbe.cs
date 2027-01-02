#if NW_TEST
namespace Nightwatch;

public partial class WatchGame
{
    static int signalStage,deadlineBefore,homeRewards;
    static int cacheRifles,homePending;
    int firstHit=-1;
    void SignalProbe(Map home,int n)
    {
        Find.TickManager.CurTimeSpeed=TimeSpeed.Paused;
        bool live=GenCommandLine.CommandLineArgPassed("nw-live");
        void Reload()
        {
            signalStage++;
            GameDataSaveLoader.SaveGame("TransmissionTest");
            step=-1;
            GameDataSaveLoader.LoadGame("TransmissionTest");
        }
        if(signalStage==0 && n==0)
        {
            Require(TileFinder.TryFindNewSiteTile(out var tile,home.Tile,2,20),"no site");
            var target=SiteMaker.MakeSite(NW.Def<SitePartDef>("Base"),tile,null,false,0f);
            Find.WorldObjects.Add(target);
            var field=GetOrGenerateMapUtility.GetOrGenerateMap(tile,new IntVec3(120,1,120),null);
            var radio=field.listerThings.AllThings.OfType<Transmitter>().Single();
            var w=field.GetComponent<WatchMap>();
            Note($"Military site {field.Size}, {w.Count} local zombies and radio at {radio.Position}");
            foreach(var z in w.Zombies.ToArray()) z.Destroy();
            foreach(var c in CellRect.WholeMap(field)) field.fogGrid.Unfog(c);
            AtHour(field,GenCommandLine.CommandLineArgPassed("nw-night")?21:10);
            var worker=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
            GenSpawn.Spawn(worker,radio.Position+IntVec3.South,field);
            worker.drafter.Drafted=true;
            field.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
            homeRewards=home.GetComponent<WatchMap>().rewards.Count;
            cacheRifles=field.listerThings.ThingsOfDef(ThingDef.Named("Gun_AssaultRifle")).Count;
            Require(radio.CanUse(worker),"cannot activate transmitter");
            worker.jobs.StartJob(JobMaker.MakeJob(NW.Def<JobDef>("Transmit"),radio),JobCondition.InterruptForced);
            for(int i=0;i<100 && !radio.Active;i++)Find.TickManager.DoSingleTick();
            Require(radio.Active && !radio.StartSignal(),"activation");
            deadlineBefore=radio.deadline;
            Note($"Activation at {NW.Now} · {radio.Direction} · {radio.entry.DistanceTo(radio.Position):F0} tiles");
            worker.Position=CellFinder.RandomClosewalkCellNear(field.Center,field,50,c=>!c.InHorDistOf(radio.Position,23));
            worker.Notify_Teleported();
            if(GenCommandLine.CommandLineArgPassed("nw-party"))
            {
                for(int i=0;i<4;i++)
                {
                    var guard=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
                    GenSpawn.Spawn(guard,CellFinder.RandomClosewalkCellNear(worker.Position,field,4),field);
                    guard.drafter.Drafted=true;
                }
                Note("Five colonists on the site");
            }
            if(live)
            {
                CameraJumper.TryJump(radio);
                Find.Selector.ClearSelection();
                Find.Selector.Select(radio);
                frames.Restart();
                return;
            }
            // Daylight investigation must damage an exposed, reachable radio.
            var walker=NW.Spawn(field,radio.Position+IntVec3.South);
            NW.State(walker).Hear(radio.Position,20);
            var job=new Hunt().TryIssueJobPackage(walker,default).Job;
            Require(job.def==JobDefOf.AttackMelee && job.targetA.Thing==radio,"radio attack "+job);
            NW.State(walker).Hear(walker.Position+IntVec3.South*5,34);
            Require(!NW.State(walker).TargetsRadio(radio,true),"decoy did not distract");
            walker.Destroy();
            var settlement=home.GetComponent<WatchMap>();
            settlement.night=6;
            settlement.StartSeventhForTest();
            homePending=settlement.ProbePending;
            Require(homePending>0,"no queued home wave");
            Reload();
            return;
        }
        var map=Find.Maps.Single(m=>m.Parent is Site s && s.MainSitePartDef.defName=="NW_Base");
        var watch=map.GetComponent<WatchMap>();
        var device=map.listerThings.AllThings.OfType<Transmitter>().SingleOrDefault();
        if(live)
        {
            Require(n<1300,"live mission timeout");
            if(n==25 && GenCommandLine.CommandLineArgPassed("nw-display"))
                ScreenshotTaker.TakeNonSteamShot("Transmission");
            if(device is {Active:true})
            {
                if(firstHit<0 && device.HitPoints<device.MaxHitPoints)
                {
                    firstHit=NW.Now-deadlineBefore+Transmitter.Duration;
                    Note($"Contact {firstHit/60f:F1}s after activation");
                }
                for(int i=0;i<10;i++)Find.TickManager.DoSingleTick();
                return;
            }
            frames.Stop();
            Note($"Live defense {n} frames, {frames.Elapsed.TotalMilliseconds/n:F2} ms/frame including ten ticks, {watch.Count} on site, radio HP {device?.HitPoints}");
            if(firstHit<0) foreach(var z in watch.Zombies)
                Note($"Straggler {z.Position} job {z.CurJob} heard {NW.State(z).heard} bearing {NW.State(z).bearing} range {z.Position.DistanceTo(map.Center):F0}");
            Require(watch.Count==8 && firstHit>=0,"no pressure on the radio");
            Note("DONE");step=-1;Root.Shutdown();return;
        }
        Require(device!=null && device.deadline==deadlineBefore,"changed deadline");
        Require(home.GetComponent<WatchMap>().trackingHorde && home.GetComponent<WatchMap>().ProbePending==homePending,
            "site changed home wave");
        if(signalStage==1)
        {
            Require(watch.radio==device && watch.Count==0 && device.remaining==8,"initial group");
            Find.TickManager.DebugSetTicksGame(device.release);
            device.AdvanceSignal();
            Require(watch.Count==2 && device.remaining==6 && watch.Zombies.All(z=>z.Position.OnEdge(map)),"first arrivals");
            watch.Zombies[0].Destroy();
            Reload();return;
        }
        if(signalStage==2)
        {
            Require(device.remaining==6 && watch.Count==1,"pending changed");
            for(int j=0;j<6;j++)
            {
                Find.TickManager.DebugSetTicksGame(NW.Now+30);
                device.AdvanceSignal();
            }
            Require(watch.Count==7 && device.remaining==0 && watch.ProbePending==0,"replacement or missing wave");
            Find.TickManager.DebugSetTicksGame(deadlineBefore);
            device.AdvanceSignal();
            Require(device.delivered==3 && watch.radio==null,"cache delivery");
            Reload();return;
        }
        device.AdvanceSignal();
        Require(device.delivered==3 && !device.StartSignal() &&
            map.listerThings.ThingsOfDef(ThingDef.Named("Gun_AssaultRifle")).Count==cacheRifles+1 &&
            home.GetComponent<WatchMap>().rewards.Count==homeRewards,"cache or home reward duplicated");
        Note("Single wave, diversion, site isolation, three reloads and cache passed");
        var origin=device.Position;
        device.Destroy();
        var replacement=(Transmitter)GenSpawn.Spawn(NW.Def<ThingDef>("Transmitter"),origin,map);
        Require(replacement.StartSignal(),"destruction fixture");
        var firstEdge=replacement.entry;
        foreach(var c in CellRect.WholeMap(map).EdgeCells)
            if(c.InHorDistOf(firstEdge,7)) map.fogGrid.Refog(CellRect.SingleCell(c));
        Find.TickManager.DebugSetTicksGame(replacement.release);
        replacement.AdvanceSignal();
        Require(replacement.remaining==8 && replacement.entry!=firstEdge && replacement.release>NW.Now,"unwarned redirect");
        foreach(var c in CellRect.WholeMap(map).EdgeCells) map.fogGrid.Refog(CellRect.SingleCell(c));
        Find.TickManager.DebugSetTicksGame(replacement.release);
        replacement.AdvanceSignal();
        Require(replacement.remaining==0 && watch.Count==7,"blocked edge spawned");
        foreach(var c in CellRect.WholeMap(map).EdgeCells) map.fogGrid.Unfog(c);
        replacement.Destroy();
        Require(watch.radio==null && replacement.remaining==0 && replacement.delivered==0,"destroyed radio");
        var other=(Transmitter)GenSpawn.Spawn(NW.Def<ThingDef>("Transmitter"),origin,map);
        Require(other.StartSignal(),"departure fixture");
        var courier=map.mapPawns.FreeColonistsSpawned.Single();
        var gun=map.listerThings.ThingsOfDef(ThingDef.Named("Gun_AssaultRifle")).OrderBy(t=>t.Position.DistanceToSquared(origin)).First();
        gun.DeSpawn();
        Require(courier.inventory.innerContainer.TryAdd(gun),"collect cache");
        courier.DeSpawn();
        other.AdvanceSignal();
        Require(watch.radio==null && other.remaining==0 && !other.Active && other.delivered==0,"departure");
        GenSpawn.Spawn(courier,CellFinder.RandomClosewalkCellNear(home.Center,home,12),home);
        Require(courier.inventory.innerContainer.Contains(gun) &&
            map.listerThings.ThingsOfDef(ThingDef.Named("Gun_AssaultRifle")).Count==cacheRifles,"return from site");
        Note("Redirect, closed edge, destruction, early departure and rifle transfer passed");
        Note("DONE");step=-1;Root.Shutdown();
    }
}
#endif
